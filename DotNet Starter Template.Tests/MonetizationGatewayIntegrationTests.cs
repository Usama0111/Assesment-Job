using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using FluentAssertions;
using DotNet_Starter_Template.Data;
using DotNet_Starter_Template.Models.Entities;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Threading.Tasks;
using Xunit;

namespace DotNet_Starter_Template.Tests
{
    public class MonetizationGatewayIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public MonetizationGatewayIntegrationTests(WebApplicationFactory<Program> factory)
        {
            var dbName = $"MonetizationGatewayTests_{Guid.NewGuid():N}";
            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));
                    services.AddDbContext<ApplicationDbContext>(options =>
                    {
                        options.UseInMemoryDatabase(dbName);
                    });
                });
            });
        }

        /// <summary>
        /// Seed using the host's service provider after CreateClient().
        /// Do not call BuildServiceProvider() inside ConfigureServices — that uses a different
        /// InMemory store than the running app, so the API would see an empty Customers table.
        /// </summary>
        private static void SeedMonetizationTestData(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (db.Customers.Any(c => c.ApiKey == "integration-key"))
            {
                return;
            }

            db.Database.EnsureCreated();
            var freeTier = db.Tiers.FirstOrDefault(t => t.Id == 1);
            if (freeTier is null)
            {
                throw new InvalidOperationException("Expected seeded Tier Id=1 after EnsureCreated.");
            }

            freeTier.MonthlyQuota = 3;
            // Avoid per-second limit (2/sec) tripping before monthly quota in a tight loop.
            freeTier.RateLimitPerSecond = 100;
            db.Customers.Add(new Customer
            {
                Id = Guid.NewGuid(),
                Name = "IntegrationCustomer",
                ApiKey = "integration-key",
                TierId = 1,
                IsActive = true
            });
            db.SaveChanges();
        }

        [Fact]
        public async Task Request_WithValidApiKey_ReturnsSuccessAndLogsUsage()
        {
            var client = _factory.CreateClient();
            SeedMonetizationTestData(_factory.Services);

            var request = new HttpRequestMessage(HttpMethod.Get, "/api/monetized/data");
            request.Headers.Add("X-Api-Key", "integration-key");

            var response = await client.SendAsync(request);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var logs = db.ApiUsageLogs.ToList();
            logs.Should().HaveCount(1);
            logs[0].Endpoint.Should().Be("/api/monetized/data");
        }

        [Fact]
        public async Task Requests_ExceedingMonthlyQuota_Return429()
        {
            var client = _factory.CreateClient();
            SeedMonetizationTestData(_factory.Services);

            for (var i = 0; i < 3; i++)
            {
                var msg = new HttpRequestMessage(HttpMethod.Get, "/api/monetized/data");
                msg.Headers.Add("X-Api-Key", "integration-key");
                var resp = await client.SendAsync(msg);
                resp.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            var lastRequest = new HttpRequestMessage(HttpMethod.Get, "/api/monetized/data");
            lastRequest.Headers.Add("X-Api-Key", "integration-key");
            var lastResponse = await client.SendAsync(lastRequest);

            lastResponse.StatusCode.Should().Be((HttpStatusCode)429);
        }
    }
}
