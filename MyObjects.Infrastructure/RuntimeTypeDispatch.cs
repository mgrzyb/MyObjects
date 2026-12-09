using System.Collections.Concurrent;
using System.Reflection;

namespace MyObjects.Infrastructure;

/// <summary>
/// Caches delegates to a generic method closed over a runtime type, so code that only has a base-typed value
/// (e.g. <see cref="IDomainEvent"/> or <see cref="ICommand{TResult}"/>) can call strongly-typed generic code
/// without per-call reflection.
/// </summary>
/// <typeparam name="TDelegate">Delegate type matching the generic method's signature once closed.</typeparam>
internal sealed class RuntimeTypeDispatch<TDelegate> where TDelegate : Delegate
{
    private readonly MethodInfo genericMethodDefinition;
    private readonly Func<Type, Type[]> typeArguments;
    private readonly ConcurrentDictionary<Type, TDelegate> cache = new();

    /// <param name="genericMethodDefinition">Static generic method definition to close and bind.</param>
    /// <param name="typeArguments">Maps the runtime type to the method's type arguments; defaults to <c>[runtimeType]</c>.</param>
    public RuntimeTypeDispatch(MethodInfo genericMethodDefinition, Func<Type, Type[]>? typeArguments = null)
    {
        if (!genericMethodDefinition.IsGenericMethodDefinition)
            throw new ArgumentException("Expected a generic method definition.", nameof(genericMethodDefinition));

        this.genericMethodDefinition = genericMethodDefinition;
        this.typeArguments = typeArguments ?? (t => [t]);
    }

    /// <summary>Creates a dispatch over a <c>private static</c> generic method of <typeparamref name="TDeclaring"/>.</summary>
    public static RuntimeTypeDispatch<TDelegate> ForPrivateStaticMethod<TDeclaring>(string methodName, Func<Type, Type[]>? typeArguments = null)
    {
        var method = typeof(TDeclaring).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static)
                     ?? throw new MissingMethodException(typeof(TDeclaring).FullName, methodName);
        return new RuntimeTypeDispatch<TDelegate>(method, typeArguments);
    }

    /// <summary>Returns the delegate for the method closed over <paramref name="runtimeType"/>.</summary>
    public TDelegate For(Type runtimeType)
    {
        return this.cache.GetOrAdd(runtimeType, t =>
            this.genericMethodDefinition.MakeGenericMethod(this.typeArguments(t)).CreateDelegate<TDelegate>());
    }
}
