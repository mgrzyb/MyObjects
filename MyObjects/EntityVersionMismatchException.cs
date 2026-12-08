using System;

namespace MyObjects;

public class EntityVersionMismatchException(IEntity entity) : Exception
{
    public IEntity Entity { get; } = entity;
}