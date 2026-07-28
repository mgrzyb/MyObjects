using NHibernate.Mapping.ByCode;

namespace MyObjects.NHibernate;

public abstract class FetchAttribute : Attribute
{
    public abstract CollectionFetchMode Mode { get; }
}

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class FetchWithSubselectAttribute : FetchAttribute
{
    public override CollectionFetchMode Mode => CollectionFetchMode.Subselect;
}

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class FetchWithJoinAttribute : FetchAttribute
{
    public override CollectionFetchMode Mode => CollectionFetchMode.Join;
}
