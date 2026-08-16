using System.Threading;
using System.Threading.Tasks;

namespace MyObjects;

public interface ICommandPipeline
{
    Task<TResult> Send<TResult>(ICommand<TResult> cmd, CancellationToken cancellationToken);
    Task<TResult> Send<TResult>(ICommand<TResult> cmd)
    {
        return this.Send(cmd, CancellationToken.None);
    }
}

public interface IMediator : ICommandPipeline
{
}