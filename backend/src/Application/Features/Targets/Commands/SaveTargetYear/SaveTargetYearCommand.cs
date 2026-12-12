using Application.Features.Targets.Constants;
using Application.Features.Targets.Queries.GetTargetYear;
using Application.Features.Targets.Rules;
using Application.Services.Repositories;
using Application.Services.Tenancy;
using Domain.Entities;
using Domain.ValueObjects;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;
using NArchitecture.Core.Mediator;
using static NArchitecture.Core.CrossCuttingConcerns.Exception.Types.ValidationException;

namespace Application.Features.Targets.Commands.SaveTargetYear;

/// <summary>
/// Saves the changed targets of one fiscal year — Owner only (<c>Targets.Write</c>; spec 0002 R3,
/// R9). All or nothing: an invalid value or a stale <see cref="Version"/> writes nothing (R4, R7).
/// Each period whose value really changes gets one history record (R6). Returns the saved year.
/// </summary>
public class SaveTargetYearCommand : IRequest<TargetYearResponse>, ISecuredRequest
{
    public int FiscalYear { get; set; }

    /// <summary>The version the screen was loaded at (0 before the year's first save).</summary>
    public int? Version { get; set; }

    public List<MonthTargetInput> Months { get; set; } = [];
    public List<QuarterTargetInput> Quarters { get; set; } = [];

    public string[] Roles => [TargetsOperationClaims.Write];

    public class SaveTargetYearCommandHandler : IRequestHandler<SaveTargetYearCommand, TargetYearResponse>
    {
        private readonly IOrganizationRepository _organizationRepository;
        private readonly IUserRepository _userRepository;
        private readonly ITargetYearStore _targetYearStore;
        private readonly ICurrentTenant _currentTenant;
        private readonly TimeProvider _timeProvider;

        public SaveTargetYearCommandHandler(
            IOrganizationRepository organizationRepository,
            IUserRepository userRepository,
            ITargetYearStore targetYearStore,
            ICurrentTenant currentTenant,
            TimeProvider timeProvider
        )
        {
            _organizationRepository = organizationRepository;
            _userRepository = userRepository;
            _targetYearStore = targetYearStore;
            _currentTenant = currentTenant;
            _timeProvider = timeProvider;
        }

        public async Task<TargetYearResponse> Handle(SaveTargetYearCommand request, CancellationToken cancellationToken)
        {
            DateTimeOffset now = _timeProvider.GetUtcNow();
            Organization organization = await GetTargetYearQuery.LoadOrganizationAsync(
                _organizationRepository,
                _currentTenant,
                cancellationToken
            );
            IReadOnlyList<int> selectable = TargetRules.SelectableYears(organization, now);
            GetTargetYearQuery.RequireSelectable(request.FiscalYear, selectable);
            FiscalYear year = new(request.FiscalYear, organization.FiscalYearStartMonth);
            List<(TargetKind, DateOnly?, int?, decimal?)> requested = periodsOf(request, year);

            TargetYearSnapshot snapshot = await _targetYearStore.LoadAsync(year.Year, cancellationToken);
            if (snapshot.Version != request.Version)
                throw new ConflictException(TargetsMessages.ChangedByAnotherUser);

            IReadOnlyList<TargetPeriodChange> changes = TargetRules.Changes(snapshot.Targets, requested);
            if (changes.Count > 0)
            {
                Guid userId = _currentTenant.RequireUserId();
                User? user = await _userRepository.GetAsync(
                    predicate: u => u.Id == userId,
                    enableTracking: false,
                    cancellationToken: cancellationToken
                );
                await _targetYearStore.SaveAsync(
                    new TargetYearSave(
                        organization.Id,
                        year.Year,
                        snapshot.Version,
                        changes,
                        userId,
                        user?.FullName ?? string.Empty,
                        now
                    ),
                    cancellationToken
                );
                snapshot = await _targetYearStore.LoadAsync(year.Year, cancellationToken);
            }
            return TargetRules.Response(organization, year, snapshot, selectable);
        }

        /// <summary>Months must be in <paramref name="year"/>; a period may come once (field errors otherwise).</summary>
        private static List<(TargetKind, DateOnly?, int?, decimal?)> periodsOf(SaveTargetYearCommand request, FiscalYear year)
        {
            List<ValidationExceptionModel> errors = [];
            List<(TargetKind, DateOnly?, int?, decimal?)> periods = [];
            for (int i = 0; i < request.Months.Count; i++)
            {
                DateOnly? month = TargetRules.ParsePeriod(request.Months[i].Period);
                if (month is null || !year.ContainsMonth(month.Value))
                    errors.Add(error($"Months[{i}].Period", TargetsMessages.MonthNotInFiscalYear));
                else if (periods.Any(p => p.Item2 == month))
                    errors.Add(error($"Months[{i}].Period", TargetsMessages.DuplicatePeriod));
                else
                    periods.Add((TargetKind.Month, month, null, request.Months[i].Amount));
            }
            for (int i = 0; i < request.Quarters.Count; i++)
            {
                int quarter = request.Quarters[i].Quarter;
                if (periods.Any(p => p.Item1 == TargetKind.Quarter && p.Item3 == quarter))
                    errors.Add(error($"Quarters[{i}].Quarter", TargetsMessages.DuplicatePeriod));
                else
                    periods.Add((TargetKind.Quarter, null, quarter, request.Quarters[i].Amount));
            }
            if (errors.Count > 0)
                throw new ValidationException(errors);
            return periods;
        }

        private static ValidationExceptionModel error(string property, string message) =>
            new() { Property = property, Errors = [message] };
    }
}

/// <summary>A month's new target ("YYYY-MM"); <see cref="Amount"/> null removes it.</summary>
public sealed class MonthTargetInput
{
    public string Period { get; set; } = string.Empty;
    public decimal? Amount { get; set; }
}

/// <summary>A quarter's (1 … 4) new manual target; <see cref="Amount"/> null removes it.</summary>
public sealed class QuarterTargetInput
{
    public int Quarter { get; set; }
    public decimal? Amount { get; set; }
}
