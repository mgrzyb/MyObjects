// ReSharper disable ArrangeThisQualifier
using System.Linq;
using System.Threading.Tasks;
using MyObjects.NHibernate;
using MyObjects.Testing.NHibernate;
using NUnit.Framework;

namespace MyObjects.Tests
{
    /// <summary>
    /// A "...Base" class is not mapped: each subclass has its own table with its own ids, so the session refuses
    /// to resolve or query the base type. A table-per-hierarchy root is mapped and keeps working.
    /// </summary>
    public class UnmappedEntityTypeTests : NHibernateDomainModelTestFixture
    {
        public UnmappedEntityTypeTests() : base(typeof(UnmappedEntityTypeTests).Assembly)
        {
        }

        [Test]
        public async Task Resolving_a_reference_to_a_transparent_base_class_throws()
        {
            var fileRef = await Given(async session =>
            {
                var file = new ProjectAttachment { Name = "a" };
                await session.Save(file);
                return file.GetReference<AttachmentBase>();
            });

            await Then(session =>
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.ThrowsAsync<UnmappedEntityTypeException>(() => session.Resolve(fileRef));
                    Assert.ThrowsAsync<UnmappedEntityTypeException>(() => session.TryResolve(fileRef));
                    Assert.ThrowsAsync<UnmappedEntityTypeException>(() => session.ResolveMany(new[] { fileRef }));
                    Assert.ThrowsAsync<UnmappedEntityTypeException>(() => session.TryResolveMany(new Reference<AttachmentBase>[0]));
                    Assert.Throws<UnmappedEntityTypeException>(() => session.Query<AttachmentBase>());
                }
                return Task.CompletedTask;
            });
        }

        [Test]
        public async Task Resolving_concrete_subclasses_of_a_transparent_base_class_works()
        {
            var (projectRef, templateRef) = await Given(async session =>
            {
                var projectFile = new ProjectAttachment { Name = "project" };
                var templateFile = new TemplateAttachment { Name = "template" };
                await session.Save(projectFile);
                await session.Save(templateFile);
                return (projectFile.GetReference(), templateFile.GetReference());
            });

            await Then(async session =>
            {
                var projectFiles = await session.ResolveMany(new[] { projectRef });
                var templateFile = await session.Resolve(templateRef);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(projectFiles.Single().Name, Is.EqualTo("project"));
                    Assert.That(templateFile.Name, Is.EqualTo("template"));
                }
            });
        }

        [Test]
        public void A_reference_typed_as_a_transparent_base_class_keeps_the_concrete_type_name()
        {
            var file = new ProjectAttachment();

            Assert.That(file.GetReference<AttachmentBase>().EntityType, Is.EqualTo(typeof(ProjectAttachment)));
        }

        [Test]
        public async Task Resolving_a_reference_to_a_table_per_hierarchy_root_works()
        {
            var (circleRef, squareRef) = await Given(async session =>
            {
                var circle = new Circle();
                var square = new Square();
                await session.Save(circle);
                await session.Save(square);
                return (circle.GetReference<Shape>(), square.GetReference<Shape>());
            });

            await Then(async session =>
            {
                var shapes = await session.ResolveMany(new[] { circleRef, squareRef });
                var circle = await session.Resolve(circleRef);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(shapes.Select(s => s.GetEntityType()), Is.EqualTo(new[] { typeof(Circle), typeof(Square) }));
                    Assert.That(circle.GetEntityType(), Is.EqualTo(typeof(Circle)));
                    Assert.That(session.Query<Shape>().Count(), Is.EqualTo(2));
                }
            });
        }

        // Transparent base class: the "Base" suffix makes each subclass map to its own table.
        public abstract class AttachmentBase : AggregateRoot
        {
            public virtual string Name { get; set; }
        }

        public class ProjectAttachment : AttachmentBase
        {
        }

        public class TemplateAttachment : AttachmentBase
        {
        }

        // Table-per-hierarchy root: an abstract class without the "Base" suffix.
        public abstract class Shape : AggregateRoot
        {
        }

        public class Circle : Shape
        {
        }

        public class Square : Shape
        {
        }
    }
}
