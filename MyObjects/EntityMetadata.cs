using MyObjects;

public abstract class EntityMetadata<TEntity>(string entityName)
    where TEntity : Entity
{
    public string EntityName { get; } = entityName;
}