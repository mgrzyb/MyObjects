using System.Reflection;
using NHibernate.Cfg;
using NHibernate.Cfg.MappingSchema;
using NHibernate.Event;
using NHibernate.Mapping;
using NHibernate.Mapping.ByCode;
using NHibernate.Type;

namespace MyObjects.NHibernate
{
    public class NHibernateConfigurationBuilder
    {
        private readonly List<Assembly> modelAssemblies = new List<Assembly>();
        private readonly List<Type> modelTypes = new List<Type>();
        private readonly ModelMappingConventions modelMappingConventions = new ModelMappingConventions();
        private readonly IPersistenceStrategy persistenceStrategy;
        private IValueProtector? valueProtector;

        public NHibernateConfigurationBuilder(IPersistenceStrategy persistenceStrategy)
        {
            this.persistenceStrategy = persistenceStrategy;
        }

        public NHibernateConfigurationBuilder AddEntitiesFromAssemblyOf<T>()
        {
            return AddEntitiesFromAssembly(typeof(T).Assembly);
        }

        public NHibernateConfigurationBuilder AddEntitiesFromAssembly(Assembly assembly)
        {
            this.modelAssemblies.Add(assembly);
            return this;
        }

        public NHibernateConfigurationBuilder AddEntitiesFromAssemblies(params Assembly[] assemblies)
        {
            foreach (var assembly in assemblies)
                this.modelAssemblies.Add(assembly);
            return this;
        }
        
        public NHibernateConfigurationBuilder AddEntities(IEnumerable<Type> types)
        {
            this.modelTypes.AddRange(types);
            return this;
        }
        
        public NHibernateConfigurationBuilder AddEntity<T>()
        {
            this.modelTypes.Add(typeof(T));
            return this;
        }

        public NHibernateConfigurationBuilder AddUserType<TValue, TUserType>() where TUserType : UserType<TValue>
        {
            this.modelMappingConventions.AddUserType<TValue, TUserType>();
            return this;
        }
        
        public NHibernateConfigurationBuilder UseValueProtector(IValueProtector protector)
        {
            this.valueProtector = protector;
            return this;
        }

        public Configuration Build()
        {
            var cfg = new Configuration();
            cfg.AppendListeners(ListenerType.LoadCollection, new [] { new WarnAboutSyncInitializationListener() });
            cfg.AppendListeners(ListenerType.Load, new [] { new WarnAboutSyncInitializationListener() });
            cfg.AddMapping(this.BuildModelMapping());
            this.persistenceStrategy.ApplyTo(cfg);
            CreateForeignKeysForReferenceProperties(cfg);
            this.InjectValueProtector(cfg);
            return cfg;
        }

        private void InjectValueProtector(Configuration cfg)
        {
            var protectedTypes = cfg.ClassMappings
                .SelectMany(m => m.PropertyIterator)
                .Select(p => p.Type)
                .OfType<CustomType>()
                .Select(t => t.UserType)
                .OfType<IProtectedValueUserType>()
                .ToList();

            if (protectedTypes.Count == 0)
                return;

            if (this.valueProtector == null)
                throw new InvalidOperationException(
                    $"The model contains protected values (IProtectedOpaqueString<T>) but no {nameof(IValueProtector)} was configured.");

            foreach (var protectedType in protectedTypes)
                protectedType.Protector = this.valueProtector;
        }

        private static void CreateForeignKeysForReferenceProperties(Configuration cfg)
        {
            foreach (var classMapping in cfg.ClassMappings)
            {
                foreach(var property in classMapping.PropertyIterator)
                {
                    if (property.Type is CustomType { UserType: IReferenceUserType referenceUserType })
                    {
                        var referenced = cfg.GetClassMapping(referenceUserType.ReferencedEntityType);

                        classMapping.Table.CreateForeignKey(
                            $"FK_{classMapping.Table.Name}_{property.ColumnIterator.OfType<Column>().First().Name}_{referenced.Table.Name}",
                            property.ColumnIterator.OfType<Column>(),
                            referenced.EntityName,
                            referenced.IdentifierProperty.ColumnIterator.OfType<Column>());
                    }
                }
            }
        }

        private HbmMapping BuildModelMapping()
        {
            var modelMapper = new ConventionModelMapper();
            this.modelMappingConventions.ApplyTo(modelMapper);

            var entityTypes = this.modelAssemblies
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(Entity).IsAssignableFrom(t))
                .Where(t => !t.IsGenericType)
                .Concat(this.modelTypes)
                .ToHashSet();

            foreach (var modelType in entityTypes.ToList())
            {
                // Ensure all base types are added to modelTypes
                // This ensures that closed generic types used as base classes are mapped
                modelType.GetBaseTypes()
                    .Where(t => typeof(Entity).IsAssignableFrom(t))
                    .ToList()
                    .ForEach(t => entityTypes.Add(t));
            }

            foreach (var r in entityTypes.Where(t => typeof(AggregateRoot).IsAssignableFrom(t)))
            {
                this.modelMappingConventions.AddUserType(typeof(Reference<>).MakeGenericType(r), typeof(ReferenceUserType<>).MakeGenericType(r));
            }
            
            var protectedOpaqueStringTypes = this.modelAssemblies
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(IProtectedOpaqueString<>).MakeGenericType(t).IsAssignableFrom(t))
                .ToHashSet();

            foreach (var protectedValueType in protectedOpaqueStringTypes)
            {
                this.modelMappingConventions.AddUserType(protectedValueType, typeof(ProtectedOpaqueStringUserType<>).MakeGenericType(protectedValueType));
            }

            var opaqueStringTypes = this.modelAssemblies
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(IOpaqueString<>).MakeGenericType(t).IsAssignableFrom(t))
                .Where(t => !protectedOpaqueStringTypes.Contains(t))
                .ToHashSet();

            foreach (var stringValueType in opaqueStringTypes)
            {
                this.modelMappingConventions.AddUserType(stringValueType, typeof(OpaqueStringUserType<>).MakeGenericType(stringValueType));
            }

            var opaqueIntTypes = this.modelAssemblies
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(IOpaqueInt<>).MakeGenericType(t).IsAssignableFrom(t))
                .ToHashSet();

            foreach (var intValueType in opaqueIntTypes)
            {
                this.modelMappingConventions.AddUserType(intValueType, typeof(OpaqueIntUserType<>).MakeGenericType(intValueType));
            }
            
            this.persistenceStrategy.ApplyTo(modelMapper);

            var mapping = modelMapper.CompileMappingFor(entityTypes);
            return mapping;
        }
    }

    public class WarnAboutSyncInitializationListener : IInitializeCollectionEventListener, ILoadEventListener
    {
        public Task OnInitializeCollectionAsync(InitializeCollectionEvent @event, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
        
        public void OnInitializeCollection(InitializeCollectionEvent @event)
        {
            Console.WriteLine("WARN: Sync initialization of collection: " + @event.Collection.Role + " with owner: " + @event.Collection.Owner);
        }

        public Task OnLoadAsync(LoadEvent @event, LoadType loadType, CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }

        public void OnLoad(LoadEvent @event, LoadType loadType)
        {
            Console.WriteLine("WARN: Sync load of entity: " + @event.EntityClassName + " with ID: " + @event.EntityId);
        }
    }
}