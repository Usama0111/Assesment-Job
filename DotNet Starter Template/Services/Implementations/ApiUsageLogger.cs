using DotNet_Starter_Template.Data;
using DotNet_Starter_Template.Models.Entities;
using DotNet_Starter_Template.Services.Interfaces;

namespace DotNet_Starter_Template.Services.Implementations
{
    public class ApiUsageLogger : IApiUsageLogger
    {
        private readonly ApplicationDbContext _dbContext;

        public ApiUsageLogger(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task LogSuccessAsync(Guid customerId, string? userId, string endpoint, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            var log = new ApiUsageLog
            {
                CustomerId = customerId,
                UserId = userId,
                Endpoint = endpoint,
                TimestampUtc = utcNow
            };

            await _dbContext.ApiUsageLogs.AddAsync(log, cancellationToken).ConfigureAwait(false);
            await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}

