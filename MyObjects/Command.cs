using MediatR;

namespace MyObjects
{
    public class Command : IRequest<Unit>
    {
    }

    public class Command<TResponse> : IRequest<TResponse>
    {
    }
}