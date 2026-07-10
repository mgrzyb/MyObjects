using System.CommandLine;
using System.CommandLine.Invocation;
using System.Reflection;
using System.Runtime.Loader;
using System.Text;
using System.Xml.Linq;
using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;
using MyObjects.NHibernate;
using NHibernate;
using Cmd = System.CommandLine.Command;

namespace MyObjects.Tools.NHibernate
{
    public static class CommandExtensions
    {
        public static Cmd HandledBy(this Cmd command, Delegate handler)
        {
            command.Handler = CommandHandler.Create(handler);
            return command;
        }
    }

    class Program
    {
        static int Main(string[] args)
        {
            var addMigration = new Cmd("add-migration")
            {
                new Option<string>(["--connectionString", "-c"]),
                new Option<string>("--migrationsNamespace"),
                new Option<string>("--migrationsDirectory", () => "Migrations"),
                new Option<string>("--migrationsProjectPath", () => "."),
            };

            var runMigrations = new Cmd("run-migrations")
            {
                new Option<string>(["--connectionString", "-c"]),
                new Option<string>(["--migrationsAssemblyPath", "-a"]),
            };
            
            var validateSchema = new Cmd("validate-schema")
            {
                new Option<string>(["--connectionString", "-c"]),
                new Option<string>(["--migrationsAssemblyPath", "-a"]),
            };            
            var command = new RootCommand()
            {
                addMigration.HandledBy(AddMigration),
                runMigrations.HandledBy(RunMigrations),
                validateSchema.HandledBy(ValidateSchema)
            }.WithConfigurableDefaults("nh");

            return command.Invoke(args);
        }


        private static void AddMigration(string connectionString, string migrationsNamespace, string migrationsProjectPath, string migrationsDirectory)
        {
            var migrationsProjectFile = LocateProjectFile(migrationsProjectPath);
            if (migrationsProjectFile == null)
                throw new InvalidOperationException("Migrations project file not found");
            
            var migrationsAssembly = LoadAssemblyFromProject(migrationsProjectFile);
            var schemaUpdateScript = GenerateSchemaUpdateScript(migrationsAssembly, connectionString);
            
            var migrationName = DateTimeOffset.Now.ToString("yyyyMMddHHmmss");

            using var templateStreamReader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream($"{typeof(Program).Namespace}.MigrationClassTemplate.cs_"));
            var template = templateStreamReader.ReadToEnd();

            migrationsDirectory = String.IsNullOrWhiteSpace(migrationsDirectory) ? "Migrations" : migrationsDirectory;
            migrationsNamespace = String.IsNullOrWhiteSpace(migrationsNamespace) ? $"{Path.GetFileNameWithoutExtension(migrationsProjectFile.Name)}.Migrations"
                : migrationsNamespace;
            
            var migrationsOutputPath = Path.Combine(migrationsProjectFile.DirectoryName, migrationsDirectory);
            Directory.CreateDirectory(migrationsOutputPath);
            
            File.WriteAllText(Path.Combine(migrationsOutputPath, $"{migrationName}.cs"), template
                .Replace("{$Directory}", Path.GetRelativePath(migrationsProjectFile.DirectoryName, migrationsOutputPath))    
                .Replace("{$Namespace}", migrationsNamespace)    
                .Replace("{$Name}", migrationName));
            File.WriteAllText(Path.Combine(migrationsOutputPath, $"{migrationName}.sql"), schemaUpdateScript);

            
            var csprojPath = migrationsProjectFile.FullName;
            var doc = XDocument.Load(csprojPath);
            var ns = doc.Root.GetDefaultNamespace();

            var sqlRelative = Path.Combine(migrationsDirectory, $"{migrationName}.sql");

            var itemGroup = new XElement(ns + "ItemGroup",
                new XElement(ns + "None", new XAttribute("Remove", sqlRelative)),
                new XElement(ns + "EmbeddedResource", new XAttribute("Include", sqlRelative))
            );
            doc.Root.Add(itemGroup);
            doc.Save(csprojPath);
        }
        
        
        private static void RunMigrations(string connectionString, string migrationsAssemblyPath)
        {
            var migrationsAssembly = new PluginLoadContext(Path.GetDirectoryName(migrationsAssemblyPath)).LoadFromAssemblyPath(Path.GetFullPath(migrationsAssemblyPath));

            IServiceProvider serviceProvider = CreateServices();
            UpdateDatabase(serviceProvider);

            ServiceProvider CreateServices()
            {
                return new ServiceCollection()
                    // Add common FluentMigrator services
                    .AddFluentMigratorCore()
                    .ConfigureRunner(rb => rb
                        // Add database support (choose your provider)
                        .AddPostgres()
                        // Set the connection string
                        .WithGlobalConnectionString(connectionString)
                        // Define the assembly containing the migrations
                        .ScanIn(migrationsAssembly).For.All())
                    // Enable logging to console
                    .AddLogging(lb => lb.AddFluentMigratorConsole())
                    // Build the service provider
                    .BuildServiceProvider(false);
            }

            void UpdateDatabase(IServiceProvider serviceProvider)
            {
                // Instantiate the runner
                var runner = serviceProvider.GetRequiredService<IMigrationRunner>();
                runner.ListMigrations();
                // Execute the migrations
                runner.MigrateUp();
            }            
        }

        private static void ValidateSchema(string connectionString, string migrationsAssemblyPath)
        {
            var migrationsAssembly = new PluginLoadContext(Path.GetDirectoryName(migrationsAssemblyPath)).LoadFromAssemblyPath(Path.GetFullPath(migrationsAssemblyPath));

            var schemaToolsFactory = GetSchemaToolsFactory(migrationsAssembly);
            var schemaValidator = schemaToolsFactory.createSchemaUpdateValidator(connectionString);

            try
            {
                schemaValidator.Validate();
            }
            catch (SchemaValidationException e)
            {
                Console.WriteLine("Schema validation failed with the following errors:");
                foreach (var error in e.ValidationErrors)                {
                    Console.WriteLine($"- {error}");
                }
            }
        }

        private static Assembly LoadAssemblyFromProject(FileInfo projectFile)
        {
            if (projectFile is null || !projectFile.Exists)
                throw new InvalidOperationException("Project file not found");

            var csProj = XDocument.Load(projectFile.FullName);
            var assemblyNameElement = csProj.Descendants().SingleOrDefault(e => e.Name == "AssemblyName");

            var assemblyName = assemblyNameElement != null ? assemblyNameElement.Value : Path.GetFileNameWithoutExtension(projectFile.Name);

            var assemblyFile = Directory.EnumerateFiles(
                Path.Combine(projectFile.DirectoryName, "bin"), $"{assemblyName}.dll", SearchOption.AllDirectories)
                .Select(p => new FileInfo(p))
                .MaxBy(f => f.LastWriteTime);
            
            if (assemblyFile is null)
                throw new InvalidOperationException("Failed to locate model assembly");

            return new PluginLoadContext(assemblyFile.DirectoryName).LoadFromAssemblyPath(assemblyFile.FullName);
        }
        
        private static FileInfo? LocateProjectFile(string modelProjectPath)
        {
            if (Path.HasExtension(modelProjectPath) && Path.GetExtension(modelProjectPath).Equals(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                var projectFile = new FileInfo(modelProjectPath);
                return projectFile.Exists ? projectFile : null;
            }
            else
            {
                var projectFilePath = Directory.EnumerateFiles(modelProjectPath, "*.csproj").SingleOrDefault();
                return projectFilePath is null ? null : new FileInfo(projectFilePath);
            }
        }

        private static string GenerateSchemaUpdateScript(Assembly migrationsAssembly, string connectionString)
        {
            var schemaToolsFactory = GetSchemaToolsFactory(migrationsAssembly);

            var scriptBuilder = new StringBuilder();
            var schemaUpdate = schemaToolsFactory.CreateSchemaUpdate(connectionString);
            
            schemaUpdate.Execute((s => scriptBuilder.AppendLine($"{s};")), false);
            if (schemaUpdate.Exceptions.Any())
                throw new AggregateException(schemaUpdate.Exceptions);
            var schemaUpdateScript = scriptBuilder.ToString();
            return schemaUpdateScript;
        }

        private static ISchemaToolsFactory GetSchemaToolsFactory(Assembly migrationsAssembly)
        {

            var schemaToolsFactoryType = migrationsAssembly.GetTypes()
                .Single(t => t.IsAssignableTo(typeof(ISchemaToolsFactory)));
            var schemaToolsFactory = (ISchemaToolsFactory)Activator.CreateInstance(schemaToolsFactoryType)!;
            return schemaToolsFactory;
        }
    }
    
    public class PluginLoadContext : AssemblyLoadContext
    {
        private readonly string _pluginPath;

        public PluginLoadContext(string pluginPath)
        {
            _pluginPath = pluginPath;
        }

        protected override Assembly Load(AssemblyName assemblyName)
        {
            try
            {
                var a = Assembly.Load(assemblyName);
                if (a != null)
                    return a;
            }
            catch (Exception e)
            {
            }

            string assemblyPath = Path.Combine(_pluginPath, $"{assemblyName.Name}.dll");
            if (File.Exists(assemblyPath))
            {
                return LoadFromAssemblyPath(Path.GetFullPath(assemblyPath));
            }

            return null;
        }
    }    
}