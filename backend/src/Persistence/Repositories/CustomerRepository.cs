using Application.Services.Repositories;
using Domain.Entities;
using Persistence.Contexts;

namespace Persistence.Repositories;

public class CustomerRepository : GuidRepositoryBase<Customer>, ICustomerRepository
{
    public CustomerRepository(BaseDbContext context, TimeProvider timeProvider)
        : base(context, timeProvider) { }
}
