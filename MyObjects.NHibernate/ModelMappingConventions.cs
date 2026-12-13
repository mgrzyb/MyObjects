using System.ComponentModel.DataAnnotations;
using System.Reflection;
using NHibernate;
using NHibernate.Mapping.ByCode;
using NHibernate.Properties;
using NHibernate.UserTypes;

namespace MyObjects.NHibernate
{
    class ModelMappingConventions
    {
        private static readonly BackFieldStrategy BackFieldNamingStrategy = new BackFieldStrategy();
        private readonly Dictionary<Type, Type> userTypes = new Dictionary<Type, Type>();
        
        public void AddUserType<TValue, TType>() where TType : UserType<TValue>
        {
            this.userTypes.Add(typeof(TValue), typeof(TType));
        }

        public void AddUserType(Type valueType, Type userType)
        {
            if (!userType.IsAssignableTo(typeof(IUserType)))
                throw new ArgumentException($"Type {userType.FullName} is not a IUserType.");
            this.userTypes.Add(valueType, userType);
        }
        
        public void ApplyTo(ConventionModelMapper modelMapper)
        {
            modelMapper.IsTablePerClassHierarchy((type, declared) =>
            {
                var t = type;
                while (t != null && t != typeof(Entity))
                {
                    if (t.BaseType == typeof(Entity) || t.BaseType == typeof(AggregateRoot))
                        // "...Base" classes (e.g. WorkflowNodeBase<T>) are transparent mapped-superclasses,
                        // not hierarchy roots: each concrete subclass maps to its own table.
                        return t.IsAbstract && !IsTransparentBaseClass(t);
                    t = t.BaseType;
                }
                return false;
            });
            
            modelMapper.BeforeMapClass += (inspector, type, customizer) =>
            {
                customizer.Lazy(type.IsAssignableTo(typeof(ILazyLoadedEntity)));
                customizer.Table($"`{type.Name}`");
                customizer.Id(mapper =>
                    {
                        mapper.Generator(Generators.Identity);
                        mapper.Access(Accessor.Field);
                        mapper.Type(typeof(ReferenceUserType<>).MakeGenericType(type), null);
                    });

                customizer.Version(type.GetProperty(nameof(Entity.Version)), mapper => { });
                if (inspector.IsTablePerClassHierarchy(type))
                {
                    customizer.Discriminator(mapper => mapper.Column("Type"));
                }
            };

            modelMapper.BeforeMapJoinedSubclass += (inspector, type, customizer) =>
            {
                customizer.Key(mapper => mapper.Column(columnMapper => columnMapper.Name($"{type.BaseType.Name}Id")));
                customizer.Key(mapper => mapper.ForeignKey($"FK_{type.Name.ToUpper()}_{type.BaseType.Name.ToUpper()}"));
            };
            
            modelMapper.BeforeMapSubclass += (inspector, type, customizer) =>
            {
                customizer.DiscriminatorValue(type.Name);
            };
            
            modelMapper.BeforeMapManyToOne += (inspector, member, customizer) =>
            {
                CustomizeAccess(member, customizer);

                customizer.Column(mapper => mapper.Name(member.ToColumnName() + "Id"));
                customizer.ForeignKey(
                    $"FK_{member.GetContainerEntity(inspector).Name.ToUpper()}_{member.LocalMember.Name.ToUpper()}");
                var referenceIndexKey = member.LocalMember.GetCustomAttribute<IndexAttribute>()?.Key;
                customizer.Index(string.IsNullOrEmpty(referenceIndexKey)
                    ? $"IDX_{member.GetContainerEntity(inspector).Name.ToUpper()}_{member.LocalMember.Name.ToUpper()}"
                    : $"IDX_{referenceIndexKey.ToUpper()}");

                if (member.LocalMember.GetPropertyOrFieldType().IsSubclassOf(typeof(AggregateRoot)) == false)
                    customizer.Cascade(Cascade.Persist);

                var uniqueAttribute = member.LocalMember.GetCustomAttribute<UniqueAttribute>();
                if (uniqueAttribute != null)
                {
                    if (string.IsNullOrEmpty(uniqueAttribute.Key) == false)
                    {
                        customizer.UniqueKey($"UQ_{uniqueAttribute.Key}");
                    }
                    else
                    {
                        customizer.Unique(true);
                    }
                }
                
                var fetchAttribute = member.LocalMember.GetCustomAttribute<FetchAttribute>();
                if (fetchAttribute != null)
                {
                    customizer.Fetch(fetchAttribute.Kind);
                }
            };

            modelMapper.BeforeMapManyToMany += (inspector, member, customizer) =>
            {
                customizer.Column(mapper => mapper.Name(member.ToColumnName().TrimEnd('s') + "Id"));
                customizer.ForeignKey(
                    $"FK_{member.GetContainerEntity(inspector).Name.ToUpper()}_{member.LocalMember.Name.ToUpper()}_{member.ToColumnName().TrimEnd('s') + "Id"}");
            };

            modelMapper.BeforeMapComponent += (inspector, member, customizer) =>
            {
                CustomizeAccess(member, customizer);
            };
            
            modelMapper.BeforeMapProperty += (inspector, member, customizer) =>
            {
                CustomizeAccess(member, customizer);

                var columnName = member.ToColumnName().EndsWith("Ref")
                    ? member.ToColumnName().Replace("Ref", "Id")
                    : member.ToColumnName();
                
                customizer.Column(columnName);

                var memberType = member.LocalMember.GetPropertyOrFieldType();
                var uniqueAttribute = member.LocalMember.GetCustomAttribute<UniqueAttribute>();
                if (uniqueAttribute != null)
                {
                    if (string.IsNullOrEmpty(uniqueAttribute.Key) == false)
                    {
                        customizer.UniqueKey($"UQ_{uniqueAttribute.Key}");
                    }
                    else
                    {
                        customizer.Unique(true);
                    }
                }

                var indexAttribute = member.LocalMember.GetCustomAttribute<IndexAttribute>();
                if (indexAttribute != null)
                {
                    customizer.Index(string.IsNullOrEmpty(indexAttribute.Key)
                        ? $"IDX_{member.GetContainerEntity(inspector).Name.ToUpper()}_{columnName.ToUpper()}"
                        : $"IDX_{indexAttribute.Key.ToUpper()}");
                }

                if (this.userTypes.TryGetValue(memberType, out var userType))
                {
                    customizer.Type(userType, null);
                }

                if (memberType == typeof(byte[]))
                {
                    customizer.Length(int.MaxValue);
                }
                else if (memberType == typeof(string))
                {
                    var maxLengthAttribute = member.LocalMember.GetCustomAttribute<MaxLengthAttribute>();
                    if (maxLengthAttribute != null)
                    {
                        if (maxLengthAttribute.Length > 4000)
                        {
                            customizer.Type(NHibernateUtil.StringClob);
                        }
                        else
                        {
                            customizer.Length(maxLengthAttribute.Length);
                        }
                    }
                }
            };
            

            modelMapper.BeforeMapBag += OnBeforeMapCollection;
            modelMapper.BeforeMapList += OnBeforeMapCollection;
            modelMapper.BeforeMapList += (inspector, member, customizer) =>
            {
                customizer.Inverse(false);
                customizer.Index(m => m.Column("`Index`"));
            };
            modelMapper.BeforeMapSet += OnBeforeMapCollection;
            modelMapper.BeforeMapIdBag += OnBeforeMapCollection;

            modelMapper.BeforeMapElement += (inspector, member, customizer) => { customizer.Column("Value"); };

            modelMapper.IsEntity((type, b) =>
                typeof(Entity).IsAssignableFrom(type) &&
                type != typeof(Entity) &&
                type != typeof(AggregateRoot) &&
                !IsTransparentBaseClass(type));

            modelMapper.IsRootEntity((type, b) =>
                type.BaseType == typeof(Entity) ||
                type.BaseType == typeof(AggregateRoot) ||
                IsTransparentBaseClass(type.BaseType));
            
            modelMapper.IsVersion((property, b) => property.Name == nameof(Entity.Version));
            modelMapper.IsProperty((info, declared) => declared || this.userTypes.ContainsKey(info.GetPropertyOrFieldType()));
            modelMapper.IsPersistentProperty((info, declared) => declared || (info is PropertyInfo p && p.GetCustomAttribute<TransientAttribute>() == null && p.Name != "Ref"));
            modelMapper.IsManyToOne((memberInfo, declared) =>
            {
                if (declared)
                    return true;

                var propertyType = memberInfo.GetPropertyOrFieldType();
                return typeof(Entity).IsAssignableFrom(propertyType);
            });
            modelMapper.IsOneToMany((memberInfo, declared) =>
            {
                if (declared)
                    return true;

                var collectionType = memberInfo.GetPropertyOrFieldType();

                return collectionType.IsEnumerable(out var elementType) &&
                       elementType.IsAssignableTo(typeof(Entity)) &&
                       (elementType.IsAssignableTo(typeof(AggregateRoot)) == false || elementType == memberInfo.DeclaringType);
            });

            modelMapper.IsManyToMany((memberInfo, declared) =>
            {
                if (declared)
                    return true;
                return memberInfo.GetPropertyOrFieldType().IsEnumerable(out var elementType) 
                       && elementType.IsAssignableTo(typeof(AggregateRoot)) 
                       && memberInfo.DeclaringType != elementType;
            });
            
            modelMapper.IsList((info, declared) =>
            {
                if (declared)
                    return true;

                var backingField = info.DeclaringType.GetField(info.Name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase);

                var propertyType = backingField?.GetPropertyOrFieldType() ?? info.GetPropertyOrFieldType();
                var isGenericList = propertyType.IsGenericType &&
                                    (propertyType.GetGenericTypeDefinition() == typeof(IList<>));
                return isGenericList;
            });
            
            modelMapper.IsBag((info, declared) =>
            {
                if (declared)
                    return true;

                var backingField = info.DeclaringType.GetField(info.Name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.IgnoreCase);

                var propertyType = backingField?.GetPropertyOrFieldType() ?? info.GetPropertyOrFieldType();
                var isGenericList = propertyType.IsGenericType &&
                                    (propertyType.GetGenericTypeDefinition() == typeof(ICollection<>) || propertyType.GetGenericTypeDefinition() == typeof(ILazyLoadedCollection<>));
                return isGenericList;
            });
            
        }

        // A "...Base" class (e.g. WorkflowNodeBase<T>) is a transparent mapped-superclass: it is not
        // mapped as its own entity/table, and its persistent members are flattened into each concrete
        // subclass. Used by the IsEntity / IsRootEntity / IsTablePerClassHierarchy conventions.
        private static bool IsTransparentBaseClass(Type? type)
            => type != null && type.Name.Split('`')[0].EndsWith("Base");

        private static void CustomizeAccess(PropertyPath member, IEntityPropertyMapper customizer)
        {
            if (member.LocalMember is PropertyInfo p)
            {
                var backField = member.LocalMember.DeclaringType.GetField(BackFieldNamingStrategy.GetFieldName(p.Name), BindingFlags.Instance | BindingFlags.NonPublic);
                if (backField != null)
                {
                    customizer.Access(Accessor.Backfield);
                }
                else if (PropertyToField.GetBackFieldInfo(p) != null)
                {
                    customizer.Access(Accessor.Field);
                }
            }
        }

        private static void OnBeforeMapCollection(IModelInspector inspector, PropertyPath member,
            ICollectionPropertiesMapper customizer)
        {
            CustomizeAccess(member, customizer);

            var collectionType = member.LocalMember.GetPropertyOrFieldType();
            if (collectionType.IsEnumerable(out var collectionElementType) && collectionType.IsAssignableTo(typeof(ILazyLoadedEnumerable<>).MakeGenericType(collectionElementType)))
            {
                customizer.Lazy(CollectionLazy.Lazy);
                customizer.Type(
                    typeof(PersistentAsyncLazyBagType<>).MakeGenericType(collectionElementType));
            }
            else
            {
                customizer.Lazy(CollectionLazy.Extra);
            }

            if(member.LocalMember.GetCustomAttribute<FetchAttribute>() is {} fetch)
            {
                customizer.Fetch(fetch.Mode);
            }

            if (member.LocalMember.GetCustomAttribute<BatchAttribute>() is { } batch)
            {
                customizer.BatchSize(batch.Size);
            }

            customizer.Key(mapper =>
            {
                mapper.Column(columnMapper => columnMapper.Name(member.GetContainerEntity(inspector).Name + "Id"));
                if (inspector.IsManyToManyItem(member.LocalMember))
                {
                    mapper.ForeignKey(
                        $"FK_{member.GetContainerEntity(inspector).Name.ToUpper()}_{member.LocalMember.Name.ToUpper()}_{member.GetContainerEntity(inspector).Name + "Id"}");
                }
                else
                {
                    var a = collectionType;
                    if (a.IsEnumerable(out var elementType))
                    {
                        mapper.ForeignKey(
                            $"FK_{elementType.Name.ToUpper()}_{member.GetContainerEntity(inspector).Name.ToUpper()}");
                    }
                }
            });

            if (inspector.IsManyToManyItem(member.LocalMember))
            {
                customizer.Table(member.LocalMember.DeclaringType.Name + "_" + member.LocalMember.Name);
            }
            else
            {
                if (collectionType.IsEnumerable(out var elementType) && typeof(Entity).IsAssignableFrom(elementType))
                {
                    var parentRef = elementType
                        .GetProperties()
                        .SingleOrDefault(p => p.PropertyType == member.GetContainerEntity(inspector));

                    if (parentRef == null)
                    {
                        customizer.Key(o => o.Column($"{member.GetContainerEntity(inspector).Name}Id"));
                        customizer.Inverse(false);
                    }
                    else
                    {

                        customizer.Key(o => o.Column($"{parentRef.Name}Id"));
                        customizer.Inverse(true);
                    }
                    
                    if (!typeof(AggregateRoot).IsAssignableFrom(elementType)) 
                        customizer.Cascade(Cascade.All.Include(Cascade.DeleteOrphans));
                }

            }
        }
    }
}