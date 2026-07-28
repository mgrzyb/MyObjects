namespace MyObjects.NHibernate;

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class BatchAttribute : Attribute
{
    public int Size { get; }

    public BatchAttribute(int size)
    {
        this.Size = size;
    }
}