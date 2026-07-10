namespace MyObjects.Functions;

public interface IFunctionArgumentResolver<in TContext>
{
    Task<TValue?> TryResolve<TValue>(string name, TContext context);
}