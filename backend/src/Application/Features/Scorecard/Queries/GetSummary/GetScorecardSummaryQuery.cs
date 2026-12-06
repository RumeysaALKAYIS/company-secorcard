using Application.Features.Scorecard.Constants;
using Application.Services.Repositories;
using Application.Services.Tenancy;
using Domain.Entities;
using NArchitecture.Core.Application.Pipelines.Authorization;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;
using NArchitecture.Core.Mediator;

namespace Application.Features.Scorecard.Queries.GetSummary;

/// <summary>
/// The scorecard summary of the caller's organization (R7). In this slice there are no quotes,
/// jobs, expenses or targets yet, so every hero value is empty (null) and the trend has no points.
/// </summary>
public class GetScorecardSummaryQuery : IRequest<ScorecardSummaryResponse>, ISecuredRequest
{
    public string[] Roles => [ScorecardOperationClaims.Read];

    public class GetScorecardSummaryQueryHandler : IRequestHandler<GetScorecardSummaryQuery, ScorecardSummaryResponse>
    {
        private readonly IOrganizationRepository _organizationRepository;
        private readonly ICurrentTenant _currentTenant;
        private readonly TimeProvider _timeProvider;

        public GetScorecardSummaryQueryHandler(
            IOrganizationRepository organizationRepository,
            ICurrentTenant currentTenant,
            TimeProvider timeProvider
        )
        {
            _organizationRepository = organizationRepository;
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
                ) ?? throw new AuthorizationException("Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.");

            return new ScorecardSummaryResponse(
                PeriodLabel: organization.CurrentQuarterAt(_timeProvider.GetUtcNow()).Label,
                Currency: organization.Currency,
                QuarterTarget: new QuarterTargetCard(Target: null, Actual: null),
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

/// <summary>Hero card 1: the quarter's target → collected so far.</summary>
public sealed record QuarterTargetCard(decimal? Target, decimal? Actual);

/// <summary>"Aylık hedef vs gerçekleşme — son 6 ay"; Period is YYYY-MM.</summary>
public sealed record MonthlyTargetPoint(string Period, decimal? Target, decimal? Actual);
