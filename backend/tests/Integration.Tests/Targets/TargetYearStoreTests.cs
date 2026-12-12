using Application.Services.Repositories;
using Domain.Entities;
using Integration.Tests.Infrastructure;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;
using Persistence.Contexts;

namespace Integration.Tests.Targets;

/// <summary>
/// Spec 0002 R3, R7, D12 below the API: a save is all-or-nothing, raises the year's version only from
/// the version it was loaded at, and stays inside its organization.
/// </summary>
[Trait("Category", "Integration")]
public class TargetYearStoreTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public TargetYearStoreTests(ApiFactory factory) => _factory = factory;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static TargetPeriodChange month(int m, decimal? oldAmount, decimal? newAmount) =>
        new(TargetKind.Month, new DateOnly(2026, m, 1), null, oldAmount, newAmount);

    private TargetYearSave save(TestUser user, int expectedVersion, params TargetPeriodChange[] changes) =>
        new(user.OrganizationId, 2026, expectedVersion, changes, user.Id, user.FullName, _factory.Clock.GetUtcNow());

    [Fact]
    public async Task FirstSave_CreatesVersion1_TargetsAndOneHistoryRecordPerChange()
    {
        TestUser owner = await _factory.CreateOrganizationWithUserAsync();
        (BaseDbContext context, ITargetYearStore store) = _factory.CreateTargetStore(owner.OrganizationId);
        await using (context)
        {
            await store.SaveAsync(save(owner, 0, month(10, null, 1_500_000m), month(11, null, 1_500_000m)), Ct);

            TargetYearSnapshot snapshot = await store.LoadAsync(2026, Ct);
            Assert.Equal(1, snapshot.Version);
            Assert.Equal(2, snapshot.Targets.Count);
            Assert.All(snapshot.Targets, t => Assert.Equal(1_500_000m, t.Amount));
            Assert.Equal(2, snapshot.History.Count);
            Assert.Single(snapshot.History.Select(h => h.ChangeSetId).Distinct());
        }
    }

    [Fact]
    public async Task StaleVersion_IsRejected_AndNothingIsWritten()
    {
        TestUser owner = await _factory.CreateOrganizationWithUserAsync();
        (BaseDbContext first, ITargetYearStore firstStore) = _factory.CreateTargetStore(owner.OrganizationId);
        (BaseDbContext second, ITargetYearStore secondStore) = _factory.CreateTargetStore(owner.OrganizationId);
        await using (first)
        await using (second)
        {
            await firstStore.SaveAsync(save(owner, 0, month(12, null, 1_000_000m)), Ct);
            await firstStore.SaveAsync(save(owner, 1, month(12, 1_000_000m, 1_200_000m)), Ct);

            await Assert.ThrowsAsync<ConflictException>(() =>
                secondStore.SaveAsync(save(owner, 1, month(12, 1_000_000m, 9m), month(11, null, 9m)), Ct)
            );

            TargetYearSnapshot snapshot = await secondStore.LoadAsync(2026, Ct);
            Assert.Equal(2, snapshot.Version);
            Assert.Equal(1_200_000m, Assert.Single(snapshot.Targets).Amount);
            Assert.Equal(2, snapshot.History.Count);
        }
    }

    [Fact]
    public async Task RacingFirstSaves_AtMostOneWins()
    {
        TestUser owner = await _factory.CreateOrganizationWithUserAsync();
        (BaseDbContext a, ITargetYearStore storeA) = _factory.CreateTargetStore(owner.OrganizationId);
        (BaseDbContext b, ITargetYearStore storeB) = _factory.CreateTargetStore(owner.OrganizationId);
        await using (a)
        await using (b)
        {
            Task[] saves =
            [
                storeA.SaveAsync(save(owner, 0, month(1, null, 1m)), Ct),
                storeB.SaveAsync(save(owner, 0, month(1, null, 2m)), Ct),
            ];
            try
            {
                await Task.WhenAll(saves);
            }
            catch (ConflictException) { }

            Assert.Equal(1, saves.Count(t => t.IsCompletedSuccessfully));
            Assert.IsType<ConflictException>(saves.Single(t => t.IsFaulted).Exception!.InnerException);
            (BaseDbContext reader, ITargetYearStore readStore) = _factory.CreateTargetStore(owner.OrganizationId);
            await using (reader)
            {
                TargetYearSnapshot snapshot = await readStore.LoadAsync(2026, Ct);
                Assert.Equal(1, snapshot.Version);
                Assert.Single(snapshot.History);
            }
        }
    }

    [Fact]
    public async Task OtherOrganization_SeesNothing_AndItsSaveLeavesTheFirstUntouched()
    {
        TestUser ownerA = await _factory.CreateOrganizationWithUserAsync();
        TestUser ownerB = await _factory.CreateOrganizationWithUserAsync();
        (BaseDbContext contextA, ITargetYearStore storeA) = _factory.CreateTargetStore(ownerA.OrganizationId);
        (BaseDbContext contextB, ITargetYearStore storeB) = _factory.CreateTargetStore(ownerB.OrganizationId);
        await using (contextA)
        await using (contextB)
        {
            await storeA.SaveAsync(save(ownerA, 0, month(12, null, 1_500_000m)), Ct);

            TargetYearSnapshot seenByB = await storeB.LoadAsync(2026, Ct);
            Assert.Equal(0, seenByB.Version);
            Assert.Empty(seenByB.Targets);
            Assert.Empty(seenByB.History);

            await storeB.SaveAsync(save(ownerB, 0, month(12, null, 7m)), Ct);

            TargetYearSnapshot a = await storeA.LoadAsync(2026, Ct);
            Assert.Equal(1, a.Version);
            Assert.Equal(1_500_000m, Assert.Single(a.Targets).Amount);
            Assert.Single(a.History);
        }
    }
}
