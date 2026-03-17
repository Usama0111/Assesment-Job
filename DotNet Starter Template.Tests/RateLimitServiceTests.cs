using System;
using DotNet_Starter_Template.Data;
using DotNet_Starter_Template.Models.Entities;
using DotNet_Starter_Template.Services.Implementations;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using Xunit;

namespace DotNet_Starter_Template.Tests
{
    public class RateLimitServiceTests
    {
        private static ApplicationDbContext CreateDbContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(dbName)
                .Options;

            return new ApplicationDbContext(options);
        }

        private static (ApplicationDbContext db, RateLimitService service, Customer customer, Tier tier) CreateSut(string dbName)
        {
            var db = CreateDbContext(dbName);

            var tier = new Tier
            {
                Id = 1,
                Name = "TestTier",
                MonthlyQuota = 5,
                RateLimitPerSecond = 2,
                MonthlyPrice = 0,
                IsActive = true
            };

            var customer = new Customer
            {
                Id = Guid.NewGuid(),
                Name = "TestCustomer",
                ApiKey = "test-key",
                TierId = tier.Id,
                Tier = tier,
                IsActive = true
            };

            db.Tiers.Add(tier);
            db.Customers.Add(customer);
            db.SaveChanges();

            var service = new RateLimitService(db);
            return (db, service, customer, tier);
        }

        [Fact]
        public async Task CheckAsync_AllowsRequestsBelowPerSecondLimit()
        {
            var (db, service, customer, tier) = CreateSut(nameof(CheckAsync_AllowsRequestsBelowPerSecondLimit));
            var now = DateTime.UtcNow;

            // No logs yet, should allow
            var result = await service.CheckAsync(customer, tier, now);

            result.Decision.Should().Be(Services.Interfaces.RateLimitDecision.Allowed);
        }

        [Fact]
        public async Task CheckAsync_BlocksWhenPerSecondLimitExceeded()
        {
            var (db, service, customer, tier) = CreateSut(nameof(CheckAsync_BlocksWhenPerSecondLimitExceeded));
            var now = DateTime.UtcNow;
            var secondStart = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second, DateTimeKind.Utc);

            db.ApiUsageLogs.AddRange(
                new ApiUsageLog
                {
                    CustomerId = customer.Id,
                    Endpoint = "/api/monetized/data",
                    TimestampUtc = secondStart
                },
                new ApiUsageLog
                {
                    CustomerId = customer.Id,
                    Endpoint = "/api/monetized/data",
                    TimestampUtc = secondStart.AddMilliseconds(100)
                });
            db.SaveChanges();

            var result = await service.CheckAsync(customer, tier, secondStart.AddMilliseconds(200));

            result.Decision.Should().Be(Services.Interfaces.RateLimitDecision.PerSecondLimitExceeded);
        }

        [Fact]
        public async Task CheckAsync_BlocksWhenMonthlyQuotaExceeded()
        {
            var (db, service, customer, tier) = CreateSut(nameof(CheckAsync_BlocksWhenMonthlyQuotaExceeded));
            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            for (var i = 0; i < tier.MonthlyQuota; i++)
            {
                db.ApiUsageLogs.Add(new ApiUsageLog
                {
                    CustomerId = customer.Id,
                    Endpoint = "/api/monetized/data",
                    TimestampUtc = monthStart.AddDays(1)
                });
            }

            db.SaveChanges();

            var result = await service.CheckAsync(customer, tier, monthStart.AddDays(2));

            result.Decision.Should().Be(Services.Interfaces.RateLimitDecision.MonthlyQuotaExceeded);
        }
    }
}

