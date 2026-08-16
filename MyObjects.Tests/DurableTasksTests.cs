using System.Threading;
using System.Threading.Tasks;
using Autofac;

using Moq;
using MyObjects.Testing.NHibernate;
using NUnit.Framework;

namespace MyObjects.Tests;

[TestFixture]
public class DurableTasksTests : NHibernateIntegrationTestFixture
{
    public DurableTasksTests() 
        : base(typeof(DurableTasksTests).Assembly)
    {
    }

    [Test]
    public async Task Test()
    {
        var emailSender = new Mock<IEmailSender>();
        With(b => b.RegisterInstance(emailSender.Object).AsImplementedInterfaces());            

        await When(new ConfirmOrder());
        
        emailSender.Verify(es => es.SendEmail(It.IsAny<string>(), It.IsAny<string>()), Times.Once());
    }
}

public class ConfirmOrder : Command
{
    private int attempt = 0;
    
    public class Handler : CommandHandler<ConfirmOrder>
    {
        private readonly ICommandOutbox commandOutbox;

        public Handler(IDependencies dependencies, ICommandOutbox commandOutbox) : base(dependencies)
        {
            this.commandOutbox = commandOutbox;
        }

        public override async Task Handle(ConfirmOrder command, CancellationToken cancellationToken)
        {
            command.attempt++;
            await this.commandOutbox.Enqueue(new SendEmail {Subject = "Hello world!"}, CommandExecutionMode.Blocking);
            if (command.attempt == 1)
                throw new ConcurrencyViolationException("I want to be retried");
        }
    }
}

public interface IEmailSender
{
    Task SendEmail(string subject, string recipient);
}

public class SendEmail : SerializableCommand
{
    public string Subject { get; set; }
    public string Recipient { get; set; }
    
    public class Handler(CommandHandlerBase.IDependencies dependencies, IEmailSender emailSender) : CommandHandler<SendEmail>(dependencies)
    {
        public override async Task Handle(SendEmail command, CancellationToken cancellationToken)
        {
            await emailSender.SendEmail(command.Subject, command.Recipient);
        }
    }
}