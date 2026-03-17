using DotNet_Starter_Template.Data;
using DotNet_Starter_Template.Models.Entities;
using DotNet_Starter_Template.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DotNet_Starter_Template.Services.Implementations
{
    /// <summary>
    /// Simple rate limiting implementation using the primary database for both
    /// per-second and monthly quota checks. This is sufficient for the coding
    /// challenge and keeps the logic easy to test and reason about.
    /// </summary>
    public class RateLimitService : IRateLimitService
    {
        private readonly ApplicationDbContext _dbContext;

        public RateLimitService(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<RateLimitResult> CheckAsync(Customer customer, Tier tier, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            // Compute current UTC second window
            var secondWindowStart = new DateTime(utcNow.Year, utcNow.Month, utcNow.Day, utcNow.Hour, utcNow.Minute, utcNow.Second, DateTimeKind.Utc);
            var secondWindowEnd = secondWindowStart.AddSeconds(1);

            // Per-second count based on successful API usage logs
            var currentSecondCount = await _dbContext.ApiUsageLogs
                .Where(l => l.CustomerId == customer.Id &&
                            l.TimestampUtc >= secondWindowStart &&
                            l.TimestampUtc < secondWindowEnd)
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);

            if (currentSecondCount >= tier.RateLimitPerSecond)
            {
                return new RateLimitResult
                {
                    Decision = RateLimitDecision.PerSecondLimitExceeded,
                    CurrentSecondCount = currentSecondCount,
                    RequestsThisMonth = 0
                };
            }

            // Monthly quota check
            var monthStart = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthEnd = monthStart.AddMonths(1);

            var requestsThisMonth = await _dbContext.ApiUsageLogs
                .Where(l => l.CustomerId == customer.Id &&
                            l.TimestampUtc >= monthStart &&
                            l.TimestampUtc < monthEnd)
                .CountAsync(cancellationToken)
                .ConfigureAwait(false);

            if (requestsThisMonth >= tier.MonthlyQuota)
            {
                return new RateLimitResult
                {
                    Decision = RateLimitDecision.MonthlyQuotaExceeded,
                    CurrentSecondCount = currentSecondCount,
                    RequestsThisMonth = requestsThisMonth
                };
            }

            return new RateLimitResult
            {
                Decision = RateLimitDecision.Allowed,
                CurrentSecondCount = currentSecondCount,
                RequestsThisMonth = requestsThisMonth
            };
        }
    }
}

