# Overview

The tests in the `integration` category require external services. `MailpitFixture` only requires a local Mailpit instance (see `Local testing` in the `README.md` in the root of the repository), and no user secrets:

```
dotnet test --filter "FullyQualifiedName~MailpitFixture"
```

The other senders deliver actual e-mail and require user secrets.


Right-click on the `Shuttle.Pigeon.Tests` project and click on `Manage User Secrets`.

Add the relevant sections from the following content:

```
{
  "Fixtures": {
    "Mail": {
      "Recipient": "{your-address}@domain.com",
      "Sender": "noreply@domain.com"
    }
  },
  "Shuttle": {
    "Pigeon": {
      "Postmark": {
        "ServerToken": "{server-token}"
      },
      "MailKit": {
        "Host": "mail.domain.com",
        "Username": "noreply@domain.com",
        "Password": "<Password>",
        "SenderAddress": "noreply@domain.com",
        "SenderDisplayName": "<SenderDisplayName>"
      }
    }
  }
}
```