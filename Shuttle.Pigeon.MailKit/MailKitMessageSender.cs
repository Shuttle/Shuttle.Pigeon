using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Shuttle.Contract;

namespace Shuttle.Pigeon.MailKit;

public class MailKitMessageSender(IOptions<PigeonOptions> pigeonOptions, IOptions<MailKitOptions> mailKitOptions) : IMessageSender
{
    public string Channel => "email";
    public string Name => "mailKit";

    public async Task SendAsync(Message message, CancellationToken cancellationToken = default)
    {
        Guard.AgainstNull(message);

        var mimeMessage = new MimeMessage();

        mimeMessage.From.Add(message.HasSender ? new(message.SenderDisplayName, message.Sender) : new MailboxAddress(mailKitOptions.Value.SenderDisplayName, mailKitOptions.Value.SenderAddress));

        foreach (var recipient in message.Recipients)
        {
            switch (recipient.Type)
            {
                case RecipientType.To:
                {
                    mimeMessage.To.Add(new MailboxAddress(recipient.DisplayName, recipient.Identifier));
                    break;
                }
                case RecipientType.Cc:
                {
                    mimeMessage.Cc.Add(new MailboxAddress(recipient.DisplayName, recipient.Identifier));
                    break;
                }
                case RecipientType.Bcc:
                {
                    mimeMessage.Bcc.Add(new MailboxAddress(recipient.DisplayName, recipient.Identifier));
                    break;
                }
            }
        }
        mimeMessage.Subject = message.Subject;

        var bodyBuilder = new BodyBuilder();

        if (message.ContentType.Equals("text/html", StringComparison.InvariantCultureIgnoreCase))
        {
            bodyBuilder.HtmlBody = message.Content;
        }
        else
        {
            bodyBuilder.TextBody = message.Content;
        }

        foreach (var attachment in message.GetAttachments())
        {
            await bodyBuilder.Attachments.AddAsync(attachment.Name, new MemoryStream(attachment.Content), ContentType.Parse(attachment.ContentType), CancellationToken.None);
        }

        mimeMessage.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();

        var validateServerCertificate = pigeonOptions.Value.ValidateServerCertificate;
        var dnsName = FindConnectionParameter(message, "DnsName")?.GetValue<string>() ?? mailKitOptions.Value.DnsName;

        // The default MailKit validation applies when there is nothing to override.
        if (!validateServerCertificate || !string.IsNullOrWhiteSpace(dnsName))
        {
            client.ServerCertificateValidationCallback = (_, certificate, _, errors) =>
                !validateServerCertificate || ServerCertificate.IsValid(certificate, errors, dnsName);
        }

        await client.ConnectAsync(FindConnectionParameter(message, "Host")?.GetValue<string>() ?? mailKitOptions.Value.Host, FindConnectionParameter(message, "Port")?.GetValue<int>() ?? mailKitOptions.Value.Port, SecureSocketOptions.Auto, cancellationToken);

        var username = FindConnectionParameter(message, "Username")?.GetValue<string>() ?? mailKitOptions.Value.Username;

        if (!string.IsNullOrWhiteSpace(username))
        {
            await client.AuthenticateAsync(username, FindConnectionParameter(message, "Password")?.GetValue<string>() ?? mailKitOptions.Value.Password, cancellationToken);
        }

        await client.SendAsync(mimeMessage, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    private Message.Parameter? FindConnectionParameter(Message message, string name)
    {
        return mailKitOptions.Value.AllowConnectionParameters ? message.FindParameter(name) : null;
    }
}