using System;

namespace MyObjects;


public interface IDtoFor<T>
{
}

public interface IIngressDtoFor<T> : IDtoFor<T>
{
}

public interface IPartialIngressDtoFor<T>
{
}

public interface IEgressDtoFor<T> : IDtoFor<T>
{
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class DtoIncludeAttribute<T> : Attribute where T : Attribute
{
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class DtoIncludeAttribute(string propertyName) : Attribute
{
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class DtoExcludeAttribute<T> : Attribute where T : Attribute
{
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class DtoExcludeAttribute(string propertyName) : Attribute
{
}