using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Moq;
using NUnit.Framework;
using Shuttle.Hopper;
using Shuttle.Pigeon.Messages.v1;
using Shuttle.Pigeon.Server;
using Shuttle.Pigeon.SqlServer;

namespace Shuttle.Pigeon.Tests;

[TestFixture]
public class SendRegisteredMessageHandlerFixture
{
    [TestCase("")]
    [TestCase("sender@example.test")]
    public async Task Should_be_able_to_send_registered_message_async(string sender)
    {
        var id = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<PigeonDbContext>().UseInMemoryDatabase($"{id:N}").Options;

        await using var dbContext = new PigeonDbContext(Options.Create(new PigeonSqlServerOptions()), options);

        dbContext.Messages.Add(new()
        {
            Id = id,
            Channel = "email",
            Sender = sender,
            Subject = "subject",
            Content = "content",
            ContentType = "text/plain"
        });

        await dbContext.SaveChangesAsync();

        Message? sent = null;

        var messageService = new Mock<IMessageService>();

        messageService
            .Setup(item => item.SendAsync(It.IsAny<Message>()))
            .Callback<Message>(message => sent = message)
            .Returns(Task.CompletedTask);

        await new SendRegisteredMessageHandler(dbContext, messageService.Object, new Mock<IBus>().Object)
            .HandleAsync(new SendRegisteredMessage { Id = id });

        Assert.That(sent, Is.Not.Null);
        Assert.That(sent!.Sender, Is.EqualTo(sender));
        Assert.That(sent.HasSender, Is.EqualTo(!string.IsNullOrEmpty(sender)));
        Assert.That((await dbContext.Messages.SingleAsync()).DateSent, Is.Not.Null);
    }
}
