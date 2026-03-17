using DotNet_Starter_Template.Data;
using DotNet_Starter_Template.Models.Entities;
using DotNet_Starter_Template.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DotNet_Starter_Template.Services.Implementations
{
    public class MonetizationCustomerResolver : IMonetizationCustomerResolver
    {
        private readonly ApplicationDbContext _dbContext;

        public MonetizationCustomerResolver(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<(Customer customer, Tier tier)?> ResolveCustomerAsync(string apiKey, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return null;
            }

            var customer = await _dbContext.Customers
                .Include(c => c.Tier)
                .FirstOrDefaultAsync(c => c.ApiKey == apiKey && c.IsActive && c.Tier != null && c.Tier.IsActive, cancellationToken)
                .ConfigureAwait(false);

            if (customer?.Tier == null)
            {
                return null;
            }

            return (customer, customer.Tier);
        }
    }
}

