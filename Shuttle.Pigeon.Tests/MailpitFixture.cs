using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Shuttle.Pigeon.MailKit;

namespace Shuttle.Pigeon.Tests;

/// <summary>
///     Requires Mailpit on its default ports. See the `README.md` in the root of the repository.
/// </summary>
[TestFixture]
public class MailpitFixture
{
    [Test]
    [Category("integration")]
    public async Task Should_be_able_to_send_to_mailpit_async()
    {
        var recipient = $"{Guid.NewGuid():N}@example.test";

        var options = new MailKitOptions
        {
            Host = "localhost",
            Port = 1025,
            SenderAddress = "sender@example.test",
            SenderDisplayName = "Sender",
            AllowConnectionParameters = false
        };

        await new MailKitMessageSender(Options.Create(new PigeonOptions()), Options.Create(options)).SendAsync(
            new Message(Guid.NewGuid(), "email", "<h1>Hello</h1> <b>World</b>", "text/html")
                .AddRecipient(new(recipient, RecipientType.To))
                .AddParameter(new("Host", "ignored.invalid"))
                .WithSubject($"Sent from {nameof(MailpitFixture)}"));

        using var client = new HttpClient { BaseAddress = new("http://localhost:8025") };

        var result = await client.GetFromJsonAsync<JsonElement>($"/api/v1/search?query=to:{recipient}");
        var messages = result.GetProperty("messages");

        Assert.That(messages.GetArrayLength(), Is.EqualTo(1));
        Assert.That(messages[0].GetProperty("Subject").GetString(), Is.EqualTo($"Sent from {nameof(MailpitFixture)}"));

        var message = await client.GetFromJsonAsync<JsonElement>($"/api/v1/message/{messages[0].GetProperty("ID").GetString()}");

        Assert.That(message.GetProperty("HTML").GetString(), Does.Contain("<h1>Hello</h1>"));
    }
}
