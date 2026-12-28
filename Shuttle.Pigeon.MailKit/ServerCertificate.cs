using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace Shuttle.Pigeon.MailKit;

public static class ServerCertificate
{
    /// <summary>
    ///     Determines whether the server certificate is acceptable given the expected DNS name. Only a host name mismatch may
    ///     be overridden by the DNS name; an untrusted or expired certificate is rejected unless the DNS name is `*`.
    /// </summary>
    public static bool IsValid(X509Certificate? certificate, SslPolicyErrors errors, string dnsName)
    {
        if (errors == SslPolicyErrors.None || dnsName == "*")
        {
            return true;
        }

        return errors == SslPolicyErrors.RemoteCertificateNameMismatch &&
               !string.IsNullOrWhiteSpace(dnsName) &&
               certificate is X509Certificate2 x509Certificate &&
               GetDnsNames(x509Certificate).Contains(dnsName, StringComparer.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> GetDnsNames(X509Certificate2 certificate)
    {
        var subjectAlternativeNames = certificate.Extensions
            .OfType<X509SubjectAlternativeNameExtension>()
            .SelectMany(extension => extension.EnumerateDnsNames())
            .ToList();

        return subjectAlternativeNames.Count > 0
            ? subjectAlternativeNames
            : [certificate.GetNameInfo(X509NameType.DnsName, false)];
    }
}
