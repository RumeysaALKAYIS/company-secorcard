using Application.Features.Customers.Constants;
using Application.Features.Scorecard.Constants;
using Application.Features.Targets.Constants;
using Application.Services.Security;
using Domain.Entities;

namespace Application.Tests.Security;

/// <summary>
/// docs/security.md role → operation claim mapping. An allow-list in a sensitive area: the exact
/// claim set per role is the behavior, so the lists are pinned exactly.
/// </summary>
public class RoleOperationClaimsTests
{
    /// <summary>Spec 0003 CB-1: the owner alone also sets targets ("Hedef koy/değiştir").</summary>
    [Fact]
    public void Owner_ReadsEverything_WritesCustomersAndTargets()
    {
        Assert.Equal(
            [
                CustomersOperationClaims.Read,
                CustomersOperationClaims.Write,
                ScorecardOperationClaims.Read,
                TargetsOperationClaims.Write,
            ],
            RoleOperationClaims.NamesFor(UserRole.Owner).Order(StringComparer.Ordinal)
        );
    }

    /// <summary>Spec 0003 PB-1: Sales and Finance keep exactly their spec 0001 claims.</summary>
    [Theory]
    [InlineData(UserRole.Sales)]
    [InlineData(UserRole.Finance)]
    public void EditingRoles_ReadEverythingAndWriteCustomers(UserRole role)
    {
        Assert.Equal(
            [CustomersOperationClaims.Read, CustomersOperationClaims.Write, ScorecardOperationClaims.Read],
            RoleOperationClaims.NamesFor(role).Order(StringComparer.Ordinal)
        );
    }

    /// <summary>Spec 0003 PB-1: no role but the owner carries Targets.Write.</summary>
    [Fact]
    public void OnlyOwner_HasTargetsWrite()
    {
        UserRole[] holders = Enum.GetValues<UserRole>()
            .Where(role => RoleOperationClaims.NamesFor(role).Contains(TargetsOperationClaims.Write))
            .ToArray();
        Assert.Equal([UserRole.Owner], holders);
    }

    [Fact]
    [Trait("Rule", "D13")]
    public void Viewer_OnlyReads()
    {
        Assert.Equal(
            [CustomersOperationClaims.Read, ScorecardOperationClaims.Read],
            RoleOperationClaims.NamesFor(UserRole.Viewer).Order(StringComparer.Ordinal)
        );
    }

    [Fact]
    [Trait("Rule", "D13")]
    public void Viewer_HasNoWriteClaimOfAnyFeature()
    {
        Assert.DoesNotContain(RoleOperationClaims.NamesFor(UserRole.Viewer), n => !n.EndsWith(".Read", StringComparison.Ordinal));
    }

    [Fact]
    public void EveryRole_IsMapped()
    {
        foreach (UserRole role in Enum.GetValues<UserRole>())
            Assert.NotEmpty(RoleOperationClaims.NamesFor(role));
    }

    [Fact]
    public void For_ReturnsOperationClaimsWithTheSameNames()
    {
        Assert.Equal(RoleOperationClaims.NamesFor(UserRole.Owner), RoleOperationClaims.For(UserRole.Owner).Select(c => c.Name));
    }
}
