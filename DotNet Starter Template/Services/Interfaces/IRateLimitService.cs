using DotNet_Starter_Template.Models.Entities;

namespace DotNet_Starter_Template.Services.Interfaces
{
    public enum RateLimitDecision
    {
        Allowed,
        PerSecondLimitExceeded,
        MonthlyQuotaExceeded
    }

    public class RateLimitResult
    {
        public RateLimitDecision Decision { get; init; }

        public int CurrentSecondCount { get; init; }

        public int RequestsThisMonth { get; init; }
    }

    /// <summary>
    /// Encapsulates tier-based rate limiting and monthly quota checks.
    /// </summary>
    public interface IRateLimitService
    {
        Task<RateLimitResult> CheckAsync(Customer customer, Tier tier, DateTime utcNow, CancellationToken cancellationToken = default);
    }
}

