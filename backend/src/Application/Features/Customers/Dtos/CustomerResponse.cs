using Domain.Entities;
using NArchitecture.Core.Application.Responses;

namespace Application.Features.Customers.Dtos;

public sealed record CustomerResponse(Guid Id, string Title, string? Contact, IReadOnlyList<string> Tags) : IResponse
{
    public static CustomerResponse From(Customer customer) =>
        new(customer.Id, customer.Title, customer.Contact, customer.Tags.ToList());
}
