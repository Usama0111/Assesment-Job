using DotNet_Starter_Template.Data;
using DotNet_Starter_Template.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DotNet_Starter_Template.Services.Implementations
{
    /// <summary>
    /// Background service that periodically aggregates API usage logs into
    /// monthly summaries and calculates pricing per customer and endpoint.
    /// </summary>
    public class MonthlyUsageAggregator : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<MonthlyUsageAggregator> _logger;
        private readonly TimeSpan _interval;

        public MonthlyUsageAggregator(IServiceProvider serviceProvider, ILogger<MonthlyUsageAggregator> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;

            // For the coding challenge we aggregate once per minute to make it easy to demo.
            _interval = TimeSpan.FromMinutes(1);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("MonthlyUsageAggregator started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await AggregateCurrentMonthAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while aggregating monthly usage.");
                }

                try
                {
                    await Task.Delay(_interval, stoppingToken).ConfigureAwait(false);
                }
                catch (TaskCanceledException)
                {
                    // Ignore cancellation during delay
                }
            }

            _logger.LogInformation("MonthlyUsageAggregator stopping.");
        }

        /// <summary>
        /// Aggregates all API usage logs for the current month by customer and endpoint,
        /// and upserts entries into MonthlyUsageSummaries.
        /// </summary>
        public async Task AggregateCurrentMonthAsync(CancellationToken cancellationToken = default)
        {
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var monthEnd = monthStart.AddMonths(1);

            var usageGrouped = await dbContext.ApiUsageLogs
                .Where(l => l.TimestampUtc >= monthStart && l.TimestampUtc < monthEnd)
                .GroupBy(l => new { l.CustomerId, l.Endpoint })
                .Select(g => new
                {
                    g.Key.CustomerId,
                    g.Key.Endpoint,
                    TotalRequests = g.Count()
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            if (usageGrouped.Count == 0)
            {
                return;
            }

            var customers = await dbContext.Customers
                .Include(c => c.Tier)
                .ToDictionaryAsync(c => c.Id, cancellationToken)
                .ConfigureAwait(false);

            foreach (var item in usageGrouped)
            {
                if (!customers.TryGetValue(item.CustomerId, out var customer) || customer.Tier is null)
                {
                    continue;
                }

                var tier = customer.Tier;

                var existing = await dbContext.MonthlyUsageSummaries
                    .FirstOrDefaultAsync(m =>
                        m.CustomerId == item.CustomerId &&
                        m.MonthUtc == monthStart &&
                        m.Endpoint == item.Endpoint,
                        cancellationToken)
                    .ConfigureAwait(false);

                if (existing == null)
                {
                    existing = new MonthlyUsageSummary
                    {
                        CustomerId = item.CustomerId,
                        MonthUtc = monthStart,
                        Endpoint = item.Endpoint
                    };
                    await dbContext.MonthlyUsageSummaries.AddAsync(existing, cancellationToken)
                        .ConfigureAwait(false);
                }

                existing.TotalRequests = item.TotalRequests;
                existing.TierName = tier.Name;
                existing.MonthlyPrice = tier.MonthlyPrice;
                existing.CalculatedCost = tier.MonthlyPrice;
            }

            await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}

