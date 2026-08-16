using System;
using System.Text;
using System.Threading.Tasks;
using Autofac.Features.Indexed;
using Azure.Storage.Queues;
using Microsoft.Azure.Functions.Worker;
using MyObjects.Infrastructure;
using MyObjects.Infrastructure.Commands;
using MyObjects.Model;

namespace MyObjects.Demo.Functions.Infrastructure;

public class DurableTaskFunctions(ICommandPipeline mediator)
{

    [Function("DurableTaskRetry")]
    public async Task RunAsync([QueueTrigger("durable-tasks", Connection = "DurableTaskQueue")] string myQueueItem)
    {
        Console.WriteLine("Attempt to retry a task: " + myQueueItem);

        var messageRef = new Reference<CommandOutboxMessage>(Int32.Parse(myQueueItem));
        await mediator.Send(new ProcessCommandOutboxMessage(messageRef));
    }

    public class ScheduleRetryWhenCommandOutboxMessageCreated(DomainEventHandler.IDependencies dependencies, IIndex<string, QueueClient> queues)
        : DomainEventHandler<AggregateCreated<CommandOutboxMessage>>(dependencies)
    {
        private readonly QueueClient queue = queues["command-outbox"];

        protected override Task Handle(AggregateCreated<CommandOutboxMessage> domainEvent)
        {
            Console.WriteLine("Scheduling retry of message: " + domainEvent.Root);
            this.queue.SendMessage(Convert.ToBase64String(Encoding.UTF8.GetBytes(domainEvent.Root.GetReference().Id.ToString())), visibilityTimeout: TimeSpan.FromSeconds(30));
            return Task.CompletedTask;
        }
    }    
}