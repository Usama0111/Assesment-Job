using DotNet_Starter_Template.Models.Entities;

namespace DotNet_Starter_Template.Services.Interfaces
{
    /// <summary>
    /// Resolves customers and their tiers based on an API key provided by external callers.
    /// </summary>
    public interface IMonetizationCustomerResolver
    {
        Task<(Customer customer, Tier tier)?> ResolveCustomerAsync(string apiKey, CancellationToken cancellationToken = default);
    }
}

