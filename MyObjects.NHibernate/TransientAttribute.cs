using NHibernate;
using NHibernate.Mapping.ByCode;

namespace MyObjects.NHibernate;

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class TransientAttribute : Attribute
{
}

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

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class BatchAttribute : Attribute
{
    public int Size { get; }

    public BatchAttribute(int size)
    {
        this.Size = size;
    }
}