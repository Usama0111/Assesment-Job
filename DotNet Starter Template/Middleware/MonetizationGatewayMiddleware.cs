using System.Net;
using System.Text.Json;
using DotNet_Starter_Template.Models.Common;
using DotNet_Starter_Template.Services.Interfaces;

namespace DotNet_Starter_Template.Middleware
{
    /// <summary>
    /// Middleware that:
    /// 1. Authenticates callers using an API key.
    /// 2. Applies tier-based rate limiting and monthly quota enforcement.
    /// 3. Logs successful API usage.
    /// 
    /// It is intentionally applied only to monetized endpoints (excluding auth, swagger, and health).
    /// </summary>
    public class MonetizationGatewayMiddleware
    {
        private const string ApiKeyHeaderName = "X-Api-Key";
        private const string UserIdHeaderName = "X-User-Id";

        private readonly RequestDelegate _next;

        public MonetizationGatewayMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context,
            IMonetizationCustomerResolver customerResolver,
            IRateLimitService rateLimitService,
            IApiUsageLogger apiUsageLogger)
        {
            var path = context.Request.Path.Value ?? string.Empty;

            // Skip middleware for non-monetized endpoints
            if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/health", StringComparison.OrdinalIgnoreCase) ||
                path.StartsWith("/api/auth", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            // Only protect API endpoints (you can adjust this to your actual routing)
            if (!path.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            if (!context.Request.Headers.TryGetValue(ApiKeyHeaderName, out var apiKeyValues) ||
                string.IsNullOrWhiteSpace(apiKeyValues.FirstOrDefault()))
            {
                await WriteErrorAsync(context, HttpStatusCode.Unauthorized, "API key is missing.");
                return;
            }

            var apiKey = apiKeyValues.First()!;
            var resolved = await customerResolver.ResolveCustomerAsync(apiKey, context.RequestAborted).ConfigureAwait(false);

            if (resolved is null)
            {
                await WriteErrorAsync(context, HttpStatusCode.Unauthorized, "Invalid or inactive API key.");
                return;
            }

            var (customer, tier) = resolved.Value;

            var now = DateTime.UtcNow;
            var rateLimitResult = await rateLimitService.CheckAsync(customer, tier, now, context.RequestAborted).ConfigureAwait(false);

            if (rateLimitResult.Decision == RateLimitDecision.PerSecondLimitExceeded)
            {
                await WriteErrorAsync(context, (HttpStatusCode)429, "Per-second rate limit exceeded for your tier.");
                return;
            }

            if (rateLimitResult.Decision == RateLimitDecision.MonthlyQuotaExceeded)
            {
                await WriteErrorAsync(context, (HttpStatusCode)429, "Monthly quota exceeded for your tier.");
                return;
            }

            // Capture endpoint and user id for logging
            var endpoint = context.Request.Path.ToString();
            var userIdHeader = context.Request.Headers.TryGetValue(UserIdHeaderName, out var userIdValues)
                ? userIdValues.FirstOrDefault()
                : null;

            // Call the rest of the pipeline
            await _next(context);

            // Log only successful responses (2xx)
            if (context.Response.StatusCode is >= 200 and < 300)
            {
                await apiUsageLogger.LogSuccessAsync(customer.Id, userIdHeader, endpoint, now, context.RequestAborted)
                    .ConfigureAwait(false);
            }
        }

        private static async Task WriteErrorAsync(HttpContext context, HttpStatusCode statusCode, string message)
        {
            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json";

            var response = ApiResponse<object>.ErrorResult(message);
            var json = JsonSerializer.Serialize(response);

            await context.Response.WriteAsync(json);
        }
    }
}

