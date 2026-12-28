namespace Shuttle.Pigeon.MailKit;

public class MailKitOptions
{
    public const string SectionName = "Shuttle:Pigeon:MailKit";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;

    /// <summary>
    ///     The DNS name expected in the server certificate when it differs from the `Host`, e.g. `*.provider.net`. The
    ///     certificate must still be trusted. A value of `*` accepts any certificate.
    /// </summary>
    public string DnsName { get; set; } = string.Empty;

    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string SenderAddress { get; set; } = string.Empty;
    public string SenderDisplayName { get; set; } = string.Empty;
}