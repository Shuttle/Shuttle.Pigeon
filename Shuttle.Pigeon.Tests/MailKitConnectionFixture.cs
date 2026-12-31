using System.Text;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Shuttle.Pigeon.MailKit;

namespace Shuttle.Pigeon.Tests;

[TestFixture]
public class MailKitConnectionFixture
{
    private static Message CreateMessage()
    {
        return new Message(Guid.NewGuid(), "email", "content")
            .AddRecipient(new("recipient@example.test", RecipientType.To))
            .WithSubject("connection");
    }

    private static MailKitOptions CreateOptions(int port)
    {
        return new()
        {
            Host = "127.0.0.1",
            Port = port,
            SenderAddress = "sender@example.test",
            SenderDisplayName = "Sender"
        };
    }

    private static string GetCredentials(string username, string password)
    {
        return Convert.ToBase64String(Encoding.UTF8.GetBytes($"\0{username}\0{password}"));
    }

    private static async Task SendAsync(MailKitOptions options, Message message)
    {
        using var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        await new MailKitMessageSender(Options.Create(new PigeonOptions()), Options.Create(options)).SendAsync(message, cancellationTokenSource.Token);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Should_be_able_to_send_without_authentication_async(bool authenticationSupported)
    {
        using var server = new SmtpServerStub(authenticationSupported);

        await SendAsync(CreateOptions(server.Port), CreateMessage());
        await server.WaitAsync();

        Assert.That(server.Commands, Has.None.StartsWith("AUTH"));
        Assert.That(server.Data, Does.Contain("Subject: connection"));
    }

    [Test]
    public async Task Should_be_able_to_send_with_authentication_async()
    {
        using var server = new SmtpServerStub(true);

        var options = CreateOptions(server.Port);

        options.Username = "options-username";
        options.Password = "options-password";

        await SendAsync(options, CreateMessage());
        await server.WaitAsync();

        Assert.That(server.Commands, Has.One.EqualTo($"AUTH PLAIN {GetCredentials("options-username", "options-password")}"));
    }

    [Test]
    public async Task Should_be_able_to_use_connection_parameters_async()
    {
        using var optionsServer = new SmtpServerStub(true);
        using var parameterServer = new SmtpServerStub(true);

        await SendAsync(CreateOptions(optionsServer.Port), CreateMessage().AddParameters(
        [
            new("Host", "127.0.0.1"),
            new("Port", $"{parameterServer.Port}"),
            new("Username", "parameter-username"),
            new("Password", "parameter-password")
        ]));

        await parameterServer.WaitAsync();

        Assert.That(parameterServer.Commands, Has.One.EqualTo($"AUTH PLAIN {GetCredentials("parameter-username", "parameter-password")}"));
        Assert.That(parameterServer.Data, Does.Contain("Subject: connection"));
        Assert.That(optionsServer.Commands, Is.Empty);
    }

    [Test]
    public async Task Should_be_able_to_ignore_connection_parameters_async()
    {
        using var optionsServer = new SmtpServerStub(true);
        using var parameterServer = new SmtpServerStub(true);

        var options = CreateOptions(optionsServer.Port);

        options.AllowConnectionParameters = false;

        await SendAsync(options, CreateMessage().AddParameters(
        [
            new("Host", "127.0.0.1"),
            new("Port", $"{parameterServer.Port}"),
            new("Username", "parameter-username"),
            new("Password", "parameter-password")
        ]));

        await optionsServer.WaitAsync();

        Assert.That(optionsServer.Commands, Has.None.StartsWith("AUTH"));
        Assert.That(optionsServer.Data, Does.Contain("Subject: connection"));
        Assert.That(parameterServer.Commands, Is.Empty);
    }
}
