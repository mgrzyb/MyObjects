using MediatR;
using Microsoft.Extensions.Logging;

namespace MyObjects.Infrastructure;


public class RetryRequestHandlerDecorator<T, K> : IRequestHandler<T, K> where T : IRequest<K>
{
    private readonly IRequestHandler<T, K> inner;
    private readonly ILogger<RetryRequestHandlerDecorator<T, K>> logger;

    public RetryRequestHandlerDecorator(IRequestHandler<T, K> inner, ILogger<RetryRequestHandlerDecorator<T, K>> logger)
    {
        this.inner = inner;
        this.logger = logger;
    }

    public async Task<K> Handle(T request, CancellationToken cancellationToken)
    {
        try
        {
            return await this.inner.Handle(request, cancellationToken);
        }
        catch (Exception ex)
        {
            var delay = TimeSpan.FromSeconds(Random.Shared.NextDouble() * 5); // Random delay between 0 and 5 seconds
            this.logger.LogWarning(ex, "Retrying command: {Request} after {Delay}", request, delay);
            await Task.Delay(delay, cancellationToken);
            try
            {
                return await this.inner.Handle(request, cancellationToken);
            } 
            catch (Exception retryEx)
            {
                this.logger.LogError(retryEx, "Failed to handle command after retry: {Request}", request);
                throw;
            }
        }
    }
}