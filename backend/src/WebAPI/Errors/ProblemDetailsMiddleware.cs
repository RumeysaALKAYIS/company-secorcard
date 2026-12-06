using System.Globalization;
using Application.Services.Auth;
using Microsoft.AspNetCore.Mvc;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;

namespace WebAPI.Errors;

/// <summary>
/// The single error pattern (docs/conventions.md "Error handling"), active in every environment:
/// exceptions become RFC 7807 ProblemDetails with a correlation id. Known exception types carry
/// their (user-facing, Turkish) message; anything unexpected gets a generic message only —
/// never a stack trace, SQL, or an internal type name. Details go to the log only.
/// </summary>
public sealed class ProblemDetailsMiddleware
{
    public const string CorrelationIdHeader = "X-Correlation-Id";
    public const string CorrelationIdExtension = "correlationId";
    public const string CodeExtension = "code";

    private readonly RequestDelegate _next;
    private readonly ILogger<ProblemDetailsMiddleware> _logger;
    private readonly TimeProvider _timeProvider;

    public ProblemDetailsMiddleware(RequestDelegate next, ILogger<ProblemDetailsMiddleware> logger, TimeProvider timeProvider)
    {
        _next = next;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.Headers[CorrelationIdHeader] = context.TraceIdentifier;
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The client went away; nothing to answer.
        }
        catch (Exception exception) when (!context.Response.HasStarted)
        {
            await writeProblemAsync(context, exception);
        }
    }

    private async Task writeProblemAsync(HttpContext context, Exception exception)
    {
        ProblemDetails problem = toProblem(context, exception);
        problem.Instance = context.Request.Path;
        problem.Extensions[CorrelationIdExtension] = context.TraceIdentifier;

        if (problem.Status >= StatusCodes.Status500InternalServerError)
            _logger.LogError(
                exception,
                "Unhandled exception for {Method} {Path}; correlation id {CorrelationId}",
                context.Request.Method,
                context.Request.Path,
                context.TraceIdentifier
            );
        else
            _logger.LogInformation(
                "Request {Method} {Path} answered {Status} ({Code}); correlation id {CorrelationId}",
                context.Request.Method,
                context.Request.Path,
                problem.Status,
                problem.Extensions[CodeExtension],
                context.TraceIdentifier
            );

        context.Response.Clear();
        context.Response.Headers[CorrelationIdHeader] = context.TraceIdentifier;
        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, "application/problem+json");
    }

    private ProblemDetails toProblem(HttpContext context, Exception exception)
    {
        switch (exception)
        {
            case ValidationException validation:
                return new ValidationProblemDetails(
                    validation
                        .Errors.GroupBy(e => e.Property ?? string.Empty)
                        .ToDictionary(g => g.Key, g => g.SelectMany(e => e.Errors ?? []).ToArray())
                )
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Gönderilen bilgiler geçersiz.",
                    Extensions = { [CodeExtension] = "validation_failed" },
                };
            case BusinessException business:
                return create(StatusCodes.Status400BadRequest, "İşlem kurala uymuyor.", business.Message, "business_rule");
            case NotFoundException notFound:
                return create(StatusCodes.Status404NotFound, "Bulunamadı.", notFound.Message, "not_found");
            case ConflictException conflict:
                return create(StatusCodes.Status409Conflict, "Çakışma.", conflict.Message, "conflict");
            case LoginLockedException locked:
                int retryAfterSeconds = Math.Max(
                    1,
                    (int)Math.Ceiling((locked.LockedUntil - _timeProvider.GetUtcNow()).TotalSeconds)
                );
                context.Response.OnStarting(() =>
                {
                    context.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
                    return Task.CompletedTask;
                });
                ProblemDetails lockedProblem = create(
                    StatusCodes.Status429TooManyRequests,
                    "Giriş geçici olarak kilitlendi.",
                    locked.Message,
                    "login_locked"
                );
                lockedProblem.Extensions["lockedUntil"] = locked.LockedUntil;
                return lockedProblem;
            // No usable session (wrong credentials, unusable refresh token, user or organization gone):
            // always 401 — the client must sign in again — whatever the request's Authorization header.
            case SessionInvalidException sessionInvalid:
                return create(StatusCodes.Status401Unauthorized, "Oturum gerekli.", sessionInvalid.Message, "unauthenticated");
            // From here on only the authorization pipeline: a missing operation claim is 403.
            case AuthorizationException when context.User.Identity?.IsAuthenticated == true:
                return create(StatusCodes.Status403Forbidden, "Yetkiniz yok.", "Bu işlem için yetkiniz yok.", "forbidden");
            case AuthorizationException authorization:
                return create(StatusCodes.Status401Unauthorized, "Oturum gerekli.", authorization.Message, "unauthenticated");
            default:
                return create(
                    StatusCodes.Status500InternalServerError,
                    "Beklenmeyen bir hata oluştu.",
                    "İşleminiz tamamlanamadı. Lütfen tekrar deneyin; sorun sürerse korelasyon kodunu iletin.",
                    "unexpected_error"
                );
        }
    }

    private static ProblemDetails create(int status, string title, string detail, string code) =>
        new()
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = $"https://httpstatuses.io/{status}",
            Extensions = { [CodeExtension] = code },
        };
}
