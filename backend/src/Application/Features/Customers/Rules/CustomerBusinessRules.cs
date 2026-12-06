using Application.Features.Customers.Constants;
using Application.Services.Localization;
using Domain.Entities;
using NArchitecture.Core.Application.Rules;
using NArchitecture.Core.CrossCuttingConcerns.Exception.Types;
using NArchitecture.Core.Localization.Abstraction;

namespace Application.Features.Customers.Rules;

public class CustomerBusinessRules : BaseBusinessRules
{
    private readonly ILocalizationService _localizationService;

    public CustomerBusinessRules(ILocalizationService localizationService)
    {
        _localizationService = localizationService;
    }

    /// <summary>A customer of another organization is invisible (tenant filter) and therefore "not found".</summary>
    public async Task CustomerShouldExist(Customer? customer)
    {
        if (customer is null)
            throw new NotFoundException(
                await _localizationService.GetProductMessageAsync(
                    CustomersMessages.CustomerNotFound,
                    CustomersMessages.SectionName
                )
            );
    }
}
