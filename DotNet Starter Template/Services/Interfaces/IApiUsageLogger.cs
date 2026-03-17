namespace DotNet_Starter_Template.Services.Interfaces
{
    public interface IApiUsageLogger
    {
        Task LogSuccessAsync(Guid customerId, string? userId, string endpoint, DateTime utcNow, CancellationToken cancellationToken = default);
    }
}

