using Application.Features.Scorecard.Constants;
using Application.Features.Targets.Rules;
using Application.Services.Auth;
using Application.Services.Repositories;
using Application.Services.Tenancy;
using Domain.Entities;
using Domain.ValueObjects;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.Mediator;

namespace Application.Features.Scorecard.Queries.GetSummary;

/// <summary>
/// The scorecard summary of the caller's organization (R7). The quarter card shows the current
/// fiscal quarter's effective target (spec 0002 R8); there are no collections, quotes, jobs or
/// expenses yet, so every other hero value and the actual are empty (null) and the trend has no points.
/// </summary>
public class GetScorecardSummaryQuery : IRequest<ScorecardSummaryResponse>, ISecuredRequest
{
    public string[] Roles => [ScorecardOperationClaims.Read];

    public class GetScorecardSummaryQueryHandler : IRequestHandler<GetScorecardSummaryQuery, ScorecardSummaryResponse>
    {
        private readonly IOrganizationRepository _organizationRepository;
        private readonly ITargetYearStore _targetYearStore;
        private readonly ICurrentTenant _currentTenant;
        private readonly TimeProvider _timeProvider;

        public GetScorecardSummaryQueryHandler(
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

        public async Task<ScorecardSummaryResponse> Handle(GetScorecardSummaryQuery request, CancellationToken cancellationToken)
        {
            Guid organizationId = _currentTenant.RequireOrganizationId();
            Organization organization =
                await _organizationRepository.GetAsync(
                    predicate: o => o.Id == organizationId,
                    enableTracking: false,
                    cancellationToken: cancellationToken
                ) ?? throw new SessionInvalidException("Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.");

            FiscalQuarter quarter = organization.CurrentQuarterAt(_timeProvider.GetUtcNow());
            FiscalYear year = new(quarter.FiscalYear, organization.FiscalYearStartMonth);
            TargetYearSnapshot targets = await _targetYearStore.LoadAsync(year.Year, cancellationToken);
            QuarterFigures figures = TargetRules.Quarter(
                year.MonthsOf(quarter.Quarter)
                    .Select(m => targets.Targets.SingleOrDefault(t => t.Kind == TargetKind.Month && t.Month == m)?.Amount),
                targets.Targets.SingleOrDefault(t => t.Kind == TargetKind.Quarter && t.Quarter == quarter.Quarter)?.Amount
            );

            return new ScorecardSummaryResponse(
                PeriodLabel: quarter.Label,
                Currency: organization.Currency,
                QuarterTarget: new QuarterTargetCard(
                    Target: figures.Effective,
                    Actual: null,
                    MonthSum: figures.MonthSum,
                    Manual: figures.Manual,
                    Difference: figures.Difference
                ),
                OpenPipeline: null,
                MonthNet: null,
                OverdueCollections: null,
                MonthlyTrend: []
            );
        }
    }
}

/// <summary>Amounts are decimal (numeric(18,2)); null means "no data yet" (shown as "—").</summary>
public sealed record ScorecardSummaryResponse(
    string PeriodLabel,
    string Currency,
    QuarterTargetCard QuarterTarget,
    decimal? OpenPipeline,
    decimal? MonthNet,
    decimal? OverdueCollections,
    IReadOnlyList<MonthlyTargetPoint> MonthlyTrend
);

/// <summary>
/// Hero card 1: the quarter's effective target → collected so far (spec 0002 R8). <see cref="Difference"/>
/// = manual − month sum, only when both are set and differ.
/// </summary>
public sealed record QuarterTargetCard(
    decimal? Target,
    decimal? Actual,
    decimal? MonthSum = null,
    decimal? Manual = null,
    decimal? Difference = null
);

/// <summary>"Aylık hedef vs gerçekleşme — son 6 ay"; Period is YYYY-MM.</summary>
public sealed record MonthlyTargetPoint(string Period, decimal? Target, decimal? Actual);
