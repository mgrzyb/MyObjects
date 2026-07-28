using NHibernate;
using NHibernate.Mapping.ByCode;

namespace MyObjects.NHibernate;

[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)]
public class TransientAttribute : Attribute
{
}