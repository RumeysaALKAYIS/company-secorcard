using Application.Services.Repositories;
using Application.Services.Tenancy;
using Domain.Entities;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;
using NArchitecture.Core.Mediator;

namespace Application.Features.Me.Queries.GetMe;

/// <summary>
/// The signed-in user for the top bar (R7, AC-1): name, role, organization and the current fiscal
/// quarter. Needs only an authenticated user (every role), no operation claim.
/// </summary>
public class GetMeQuery : IRequest<MeResponse>
{
    public class GetMeQueryHandler : IRequestHandler<GetMeQuery, MeResponse>
    {
        private readonly IUserRepository _userRepository;
        private readonly IOrganizationRepository _organizationRepository;
        private readonly ICurrentTenant _currentTenant;
        private readonly TimeProvider _timeProvider;

        public GetMeQueryHandler(
            IUserRepository userRepository,
            IOrganizationRepository organizationRepository,
            ICurrentTenant currentTenant,
            TimeProvider timeProvider
        )
        {
            _userRepository = userRepository;
            _organizationRepository = organizationRepository;
            _currentTenant = currentTenant;
            _timeProvider = timeProvider;
        }

        public async Task<MeResponse> Handle(GetMeQuery request, CancellationToken cancellationToken)
        {
            Guid userId = _currentTenant.RequireUserId();
            Guid organizationId = _currentTenant.RequireOrganizationId();

            User? user = await _userRepository.GetAsync(
                predicate: u => u.Id == userId,
                enableTracking: false,
                cancellationToken: cancellationToken
            );
            Organization? organization = await _organizationRepository.GetAsync(
                predicate: o => o.Id == organizationId,
                enableTracking: false,
                cancellationToken: cancellationToken
            );
            if (user is null || organization is null)
                throw new AuthorizationException("Oturumunuzun süresi doldu. Lütfen tekrar giriş yapın.");

            return new MeResponse(
                user.Id,
                user.FullName,
                user.Email,
                user.Role.ToString(),
                RoleLabels.For(user.Role),
                organization.Name,
                organization.CurrentQuarterAt(_timeProvider.GetUtcNow()).Label
            );
        }
    }
}

public sealed record MeResponse(
    Guid UserId,
    string FullName,
    string Email,
    string Role,
    string RoleLabel,
    string OrganizationName,
    string PeriodLabel
);
