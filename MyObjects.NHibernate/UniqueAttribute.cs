namespace MyObjects.NHibernate
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
    public class UniqueAttribute : Attribute
    {
        public UniqueAttribute()
        {
        }

        public UniqueAttribute(string key)
        {
            this.Key = key;
        }

        public string? Key { get; set; }
    }
}