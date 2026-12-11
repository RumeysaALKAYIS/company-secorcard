using Application.Services.Repositories;
using Domain.Entities;
using Persistence.Contexts;

namespace Persistence.Repositories;

public class OtpAuthenticatorRepository : GuidRepositoryBase<OtpAuthenticator>, IOtpAuthenticatorRepository
{
    public OtpAuthenticatorRepository(BaseDbContext context, TimeProvider timeProvider)
        : base(context, timeProvider) { }
}
