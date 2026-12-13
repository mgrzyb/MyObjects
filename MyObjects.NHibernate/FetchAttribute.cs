using NHibernate.Mapping.ByCode;

namespace MyObjects.NHibernate;

public abstract class FetchAttribute : Attribute
{
    public abstract CollectionFetchMode Mode { get; }
    public abstract FetchKind Kind { get; }
}

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class FetchWithSubselectAttribute : FetchAttribute
{
    public override CollectionFetchMode Mode => CollectionFetchMode.Subselect;
    public override FetchKind Kind => FetchKind.Select;
}

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class FetchWithJoinAttribute : FetchAttribute
{
    public override CollectionFetchMode Mode => CollectionFetchMode.Join;
    public override FetchKind Kind => FetchKind.Join;
}