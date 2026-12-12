using System.Collections.Frozen;
using Application.Features.Customers.Constants;
using Application.Features.Scorecard.Constants;
using Application.Features.Targets.Constants;
using Domain.Entities;
using NArchitecture.Core.Security.Entities;

namespace Application.Services.Security;

/// <summary>
/// Role → nArchitecture operation claims: the code form of the role–operation matrix in
/// docs/security.md. It is an allow-list (sensitive area): adding a claim to a role needs its own
/// mini-spec. The claims are issued into the access token; requests check them through
/// <c>ISecuredRequest.Roles</c>.
/// </summary>
public static class RoleOperationClaims
{
    private static readonly string[] _readAll = [ScorecardOperationClaims.Read, CustomersOperationClaims.Read];

    private static readonly FrozenDictionary<UserRole, string[]> _claimsByRole = new Dictionary<UserRole, string[]>
    {
        [UserRole.Owner] = [.. _readAll, CustomersOperationClaims.Write, TargetsOperationClaims.Write],
        [UserRole.Sales] = [.. _readAll, CustomersOperationClaims.Write],
        [UserRole.Finance] = [.. _readAll, CustomersOperationClaims.Write],
        [UserRole.Viewer] = [.. _readAll],
    }.ToFrozenDictionary();

    public static IReadOnlyList<string> NamesFor(UserRole role) =>
        _claimsByRole.TryGetValue(role, out string[]? names) ? names : [];

    public static IList<OperationClaim<int>> For(UserRole role) =>
        NamesFor(role).Select(name => new OperationClaim<int>(name)).ToList();
}
