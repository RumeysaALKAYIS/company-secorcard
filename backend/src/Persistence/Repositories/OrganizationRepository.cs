using Application.Services.Repositories;
using Domain.Entities;
using Persistence.Contexts;

namespace Persistence.Repositories;

public class OrganizationRepository : GuidRepositoryBase<Organization>, IOrganizationRepository
{
    public OrganizationRepository(BaseDbContext context, TimeProvider timeProvider)
        : base(context, timeProvider) { }
}
