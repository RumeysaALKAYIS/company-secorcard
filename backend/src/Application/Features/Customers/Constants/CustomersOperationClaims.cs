namespace Application.Features.Customers.Constants;

public static class CustomersOperationClaims
{
    private const string _section = "Customers";

    /// <summary>List and read customers — every role.</summary>
    public const string Read = $"{_section}.Read";

    /// <summary>Create, update, delete customers — Owner, Sales, Finance (not Viewer, D13).</summary>
    public const string Write = $"{_section}.Write";
}
