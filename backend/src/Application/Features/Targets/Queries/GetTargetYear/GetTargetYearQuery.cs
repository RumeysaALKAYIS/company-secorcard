using Application.Features.Scorecard.Constants;
using Application.Features.Targets.Constants;
using Application.Features.Targets.Rules;
using Application.Services.Auth;
using Application.Services.Repositories;
using Application.Services.Tenancy;
using Domain.Entities;
using Domain.ValueObjects;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;
using NArchitecture.Core.Mediator;
using static NArchitecture.Core.CrossCuttingConcerns.Exception.Types.ValidationException;

namespace Application.Features.Targets.Queries.GetTargetYear;

/// <summary>
/// A fiscal year of targets of the caller's organization (spec 0002 R1, R2, R5, R6). Every role
/// reads it with <c>Scorecard.Read</c> ("Karne ve tüm listeleri okuma"); no read claim of its own.
/// </summary>
public class GetTargetYearQuery : IRequest<TargetYearResponse>, ISecuredRequest
{
    public int FiscalYear { get; set; }

    public string[] Roles => [ScorecardOperationClaims.Read];

    public class GetTargetYearQueryHandler : IRequestHandler<GetTargetYearQuery, TargetYearResponse>
    {
        private readonly IOrganizationRepository _organizationRepository;
        private readonly ITargetYearStore _targetYearStore;
        private readonly ICurrentTenant _currentTenant;
        private readonly TimeProvider _timeProvider;

        public GetTargetYearQueryHandler(
            IOrganizationRepository organizationRepository,
            ITargetYearStore targetYearStore,
            ICurrentTenant currentTenant,
            TimeProvider timeProvider
        )
        {
            _organizationRepository = organizationRepository;
            _targetYearStore = targetYearStore;
            _currentTenant = currentTenant;
            _timeProvider = timeProvider;
        }

        public async Task<TargetYearResponse> Handle(GetTargetYearQuery request, CancellationToken cancellationToken)
        {
            Organization organization = await LoadOrganizationAsync(_organizationRepository, _currentTenant, cancellationToken);
            IReadOnlyList<int> selectable = TargetRules.SelectableYears(organization, _timeProvider.GetUtcNow());
            RequireSelectable(request.FiscalYear, selectable);

            FiscalYear year = new(request.FiscalYear, organization.FiscalYearStartMonth);
            TargetYearSnapshot snapshot = await _targetYearStore.LoadAsync(year.Year, cancellationToken);
            return TargetRules.Response(organization, year, snapshot, selectable);
        }
    }

    internal static async Task<Organization> LoadOrganizationAsync(
        IOrganizationRepository organizations,
        ICurrentTenant tenant,
        CancellationToken cancellationToken
    )
    {
        Guid organizationId = tenant.RequireOrganizationId();
        return await organizations.GetAsync(
                predicate: o => o.Id == organizationId,
                enableTracking: false,
                cancellationToken: cancellationToken
            ) ?? throw new SessionInvalidException("Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.");
    }

    internal static void RequireSelectable(int fiscalYear, IReadOnlyList<int> selectable)
    {
        if (!selectable.Contains(fiscalYear))
            throw new ValidationException([
                new ValidationExceptionModel { Property = "FiscalYear", Errors = [TargetsMessages.FiscalYearNotSelectable] },
            ]);
    }
}

/// <summary>
/// Amounts are decimal (numeric(18,2), whole); null means "hedef yok". Months are "YYYY-MM" in fiscal
/// order; history is newest first, times in UTC (shown in <see cref="TimeZoneId"/>).
/// </summary>
public sealed record TargetYearResponse(
    int FiscalYear,
    int FiscalYearStartMonth,
    string Currency,
    string TimeZoneId,
    int Version,
    IReadOnlyList<int> SelectableYears,
    IReadOnlyList<TargetMonthItem> Months,
    IReadOnlyList<TargetQuarterItem> Quarters,
    decimal? YearTotal,
    IReadOnlyList<TargetChangeItem> History
);

public sealed record TargetMonthItem(string Period, int Quarter, decimal? Amount);

/// <summary><see cref="Difference"/> = manual − month sum, only when both are set and differ.</summary>
public sealed record TargetQuarterItem(
    int Quarter,
    string Label,
    decimal? MonthSum,
    decimal? Manual,
    decimal? Effective,
    decimal? Difference
);

/// <summary>One history record: a month (<see cref="Period"/>) or a manual quarter (<see cref="Quarter"/>).</summary>
public sealed record TargetChangeItem(
    string? Period,
    int? Quarter,
    decimal? OldAmount,
    decimal? NewAmount,
    string ChangedByName,
    DateTimeOffset ChangedAt
);
