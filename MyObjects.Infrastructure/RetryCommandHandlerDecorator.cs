

namespace MyObjects.Infrastructure;


public class RetryCommandHandlerDecorator<T, K>(ICommandHandler<T, K> inner) : ICommandHandler<T, K>
    where T : ICommand<K>
{

    public async Task<K> Handle(T request, CancellationToken cancellationToken)
    {
        try
        {
            return await inner.Handle(request, cancellationToken);
        }
        catch // TODO: Catch only transient/concurrency exceptions or delegate to retry strategy
        {
            Console.WriteLine("Retrying command: " + request);
            return await inner.Handle(request, cancellationToken);
        }
    }
}