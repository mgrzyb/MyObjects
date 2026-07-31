namespace MyObjects
{
    public sealed class Unit
    {
        public static readonly Unit Value = new Unit();
    }

    public interface ICommand<TResponse>
    {
    }

    public class Command : ICommand<Unit>
    {
    }

    public class Command<TResponse> : ICommand<TResponse>
    {
    }
}