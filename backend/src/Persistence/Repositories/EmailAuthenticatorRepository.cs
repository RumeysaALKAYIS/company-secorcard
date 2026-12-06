using Application.Services.Repositories;
using Domain.Entities;
using Persistence.Contexts;

namespace Persistence.Repositories;

public class EmailAuthenticatorRepository : GuidRepositoryBase<EmailAuthenticator>, IEmailAuthenticatorRepository
{
    public EmailAuthenticatorRepository(BaseDbContext context, TimeProvider timeProvider)
        : base(context, timeProvider) { }
}
