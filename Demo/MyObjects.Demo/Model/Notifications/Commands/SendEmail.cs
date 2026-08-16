using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace MyObjects.Demo;

public class SendEmail : ISerializableCommand
{
    public static ICommand<Unit> Deserialize(string s)
    {
        return JsonSerializer.Deserialize<SendEmail>(s);
    }
    
    public string Subject { get; set; }
    public string Body { get; set; }

    public string Serialize()
    {
        return JsonSerializer.Serialize(this);
    }

    public class Handler(CommandHandlerBase.IDependencies dependencies, IEmailSender emailSender) : CommandHandler<SendEmail>(dependencies)
    {
        public override Task Handle(SendEmail command, CancellationToken cancellationToken)
        {
            emailSender.SendEmail(new Email {Subject = command.Subject }, "Maciek");
            return Task.CompletedTask;
        }
    }
}