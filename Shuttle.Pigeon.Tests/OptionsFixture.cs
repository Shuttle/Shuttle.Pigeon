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
}
