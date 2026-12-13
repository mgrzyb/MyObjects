namespace MyObjects.NHibernate
{
    /// <summary>
    /// Thrown when resolving or querying a type NHibernate does not map, such as a "...Base" class whose
    /// subclasses each have their own table. Resolve or query one of the concrete types instead.
    /// </summary>
    public class UnmappedEntityTypeException(Type entityType) : InvalidOperationException(
        $"{entityType.Name} is not a mapped entity. Its subclasses are stored in separate tables, so ids can " +
        "collide between them. Resolve or query a concrete type instead.")
    {
        public Type EntityType { get; } = entityType;
    }
}
