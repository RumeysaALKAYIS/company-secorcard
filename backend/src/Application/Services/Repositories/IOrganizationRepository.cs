using Domain.Entities;
using NArchitecture.Core.Persistence.Repositories;

namespace Application.Services.Repositories;

public interface IOrganizationRepository : IAsyncRepository<Organization, Guid>, IRepository<Organization, Guid> { }
