using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NUnit.Framework;
using Shuttle.Pigeon.MailKit;

namespace Shuttle.Pigeon.Tests;

[TestFixture]
public class OptionsFixture
{
    [Test]
    public void Should_be_able_to_apply_server_certificate_options()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Shuttle:Pigeon:ValidateServerCertificate"] = "false",
                ["Shuttle:Pigeon:MailKit:DnsName"] = "*.provider.net"
            })
            .Build();

        using var serviceProvider = new ServiceCollection()
            .AddPigeon(builder =>
            {
                configuration.GetSection(PigeonOptions.SectionName).Bind(builder.Options);
                builder.TryAddMailKit(configuration);
            })
            .BuildServiceProvider();

        Assert.That(serviceProvider.GetRequiredService<IOptions<PigeonOptions>>().Value.ValidateServerCertificate, Is.False);
        Assert.That(serviceProvider.GetRequiredService<IOptions<MailKitOptions>>().Value.DnsName, Is.EqualTo("*.provider.net"));
    }

    [TestCase(null, true)]
    [TestCase("true", true)]
    [TestCase("false", false)]
    public void Should_be_able_to_apply_allow_connection_parameters_option(string? value, bool expected)
    {
        var values = new Dictionary<string, string?>
        {
            ["Shuttle:Pigeon:MailKit:Host"] = "localhost"
        };

        if (value != null)
        {
            values["Shuttle:Pigeon:MailKit:AllowConnectionParameters"] = value;
        }

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        using var serviceProvider = new ServiceCollection()
            .AddPigeon(builder => builder.TryAddMailKit(configuration))
            .BuildServiceProvider();

        Assert.That(serviceProvider.GetRequiredService<IOptions<MailKitOptions>>().Value.AllowConnectionParameters, Is.EqualTo(expected));
    }

    [TestCase("", "", true)]
    [TestCase("username", "password", true)]
    [TestCase("username", "", false)]
    public void Should_be_able_to_validate_credentials(string username, string password, bool expected)
    {
        var result = new MailKitOptionsValidator().Validate(null, new()
        {
            Host = "localhost",
            Username = username,
            Password = password,
            SenderAddress = "sender@example.test",
            SenderDisplayName = "Sender"
        });

        Assert.That(result.Succeeded, Is.EqualTo(expected));
    }
}
