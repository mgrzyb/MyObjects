using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Autofac;
using Autofac.Diagnostics;
using Microsoft.Extensions.Time.Testing;
using NUnit.Framework;

namespace MyObjects.Testing;

public class ContainerBasedTestFixture
{
    private Lazy<IContainer> container;
    public IComponentContext Context => this.container.Value;

    /// <summary>
    /// Clock registered as the container's <see cref="TimeProvider"/>. A new instance is created for each test,
    /// starting at the current UTC time; advance it to simulate the passage of time.
    /// </summary>
    protected FakeTimeProvider Time { get; private set; }

    private readonly IList<Action<ContainerBuilder>> scopeConfigActions = new List<Action<ContainerBuilder>>();

    protected ContainerBasedTestFixture()
    {
    }

    [SetUp]
    public void BeginTestScope()
    {
        this.Time = new FakeTimeProvider(DateTimeOffset.UtcNow);
        this.container = new Lazy<IContainer>(() =>
        {
            var builder = new ContainerBuilder();
            builder.RegisterInstance(this.Time).As<TimeProvider>();
            foreach (var action in this.scopeConfigActions)
            {
                action(builder);
            }

            return this.CreateContainer(builder);
        });
    }

    [TearDown]
    public void DisposeTestScope()
    {
        this.container.Value.Dispose();
        this.container = null;
    }

    protected virtual IContainer CreateContainer(ContainerBuilder builder)
    {
        return builder.Build();
    }

    protected virtual void ConfigureTestScope(ContainerBuilder builder)
    {
    }

    protected ContainerBasedTestFixture With(Action<ContainerBuilder> configAction)
    {
        this.scopeConfigActions.Add(configAction);
        return this;
    }

    protected async Task RunInLifetimeScope(Func<ILifetimeScope, Task> given)
    {
        using (var scope = this.container.Value.BeginLifetimeScope(ConfigureActionScope))
        {
            await given(scope);
        }
    }

    protected async Task<K> RunInLifetimeScope<K>(Func<ILifetimeScope, Task<K>> given)
    {
        using (var scope = this.container.Value.BeginLifetimeScope(ConfigureActionScope))
        {
            return await given(scope);
        }
    }
    
    private void ConfigureActionScope(ContainerBuilder builder)
    {
        foreach (var action in this.scopeConfigActions)
        {
            action(builder);
        }
    }
}