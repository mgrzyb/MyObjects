namespace MyObjects;


public interface IDtoFor<T>
{
}

public interface IIngressDtoFor<T> : IDtoFor<T>
{
}

public interface IPartialIngressDtoFor<T> : IDtoFor<T>
{
}

public interface IEgressDtoFor<T> : IDtoFor<T>
{
}