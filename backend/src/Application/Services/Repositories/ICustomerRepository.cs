using Domain.Entities;
using NArchitecture.Core.Persistence.Repositories;

namespace Application.Services.Repositories;

/// <summary>Customers of the current organization only: the tenant filter applies to every query.</summary>
public interface ICustomerRepository : IAsyncRepository<Customer, Guid>, IRepository<Customer, Guid> { }
