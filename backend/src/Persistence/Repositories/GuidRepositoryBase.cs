using NArchitecture.Core.Persistence.Repositories;
using Persistence.Contexts;

namespace Persistence.Repositories;

/// <summary>
/// nArchitecture repository with this project's data rules: Guid v7 keys and audit timestamps from
/// the injected <see cref="TimeProvider"/> (UTC), never from the system clock.
/// </summary>
public abstract class GuidRepositoryBase<TEntity> : EfRepositoryBase<TEntity, Guid, BaseDbContext>
    where TEntity : Entity<Guid>
{
    protected TimeProvider TimeProvider { get; }

    protected GuidRepositoryBase(BaseDbContext context, TimeProvider timeProvider)
        : base(context)
    {
        TimeProvider = timeProvider;
    }

    protected DateTime UtcNow => TimeProvider.GetUtcNow().UtcDateTime;

    protected override void EditEntityPropertiesToAdd(TEntity entity)
    {
        DateTimeOffset now = TimeProvider.GetUtcNow();
        if (entity.Id == Guid.Empty)
            entity.Id = Guid.CreateVersion7(now);
        entity.CreatedDate = now.UtcDateTime;
    }

    protected override void EditEntityPropertiesToUpdate(TEntity entity)
    {
        entity.UpdatedDate = UtcNow;
    }

    protected override void EditEntityPropertiesToDelete(TEntity entity)
    {
        entity.DeletedDate = UtcNow;
    }
}
