using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using NUnit.Framework;
using Shuttle.Pigeon.MailKit;

namespace Shuttle.Pigeon.Tests;

[TestFixture]
public class ServerCertificateFixture
{
    [TestCase(SslPolicyErrors.None, "", true)]
    [TestCase(SslPolicyErrors.RemoteCertificateNameMismatch, "", false)]
    [TestCase(SslPolicyErrors.RemoteCertificateNameMismatch, "*.provider.net", true)]
    [TestCase(SslPolicyErrors.RemoteCertificateNameMismatch, "*.PROVIDER.net", true)]
    [TestCase(SslPolicyErrors.RemoteCertificateNameMismatch, "*.other.net", false)]
    [TestCase(SslPolicyErrors.RemoteCertificateChainErrors, "*.provider.net", false)]
    [TestCase(SslPolicyErrors.RemoteCertificateNameMismatch | SslPolicyErrors.RemoteCertificateChainErrors, "*.provider.net", false)]
    [TestCase(SslPolicyErrors.RemoteCertificateNameMismatch | SslPolicyErrors.RemoteCertificateChainErrors, "*", true)]
    public void Should_be_able_to_validate_server_certificate(SslPolicyErrors errors, string dnsName, bool expected)
    {
        using var key = RSA.Create(2048);

        var request = new CertificateRequest("CN=provider.net", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var subjectAlternativeNameBuilder = new SubjectAlternativeNameBuilder();

        subjectAlternativeNameBuilder.AddDnsName("provider.net");
        subjectAlternativeNameBuilder.AddDnsName("*.provider.net");
        request.CertificateExtensions.Add(subjectAlternativeNameBuilder.Build());

        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));

        Assert.That(ServerCertificate.IsValid(certificate, errors, dnsName), Is.EqualTo(expected));
    }
}
