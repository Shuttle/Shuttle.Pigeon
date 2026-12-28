# Shuttle.Pigeon

A correspondence sending service.

Shuttle.Pigeon consists of a message-processing server, a restful web API, and the NuGet packages used to interact with
them.

## Packages

| Package | Purpose |
| --- | --- |
| `Shuttle.Pigeon.RestClient` | Calls the Shuttle.Pigeon web API via `IPigeonClient`. |
| `Shuttle.Pigeon.WebApi.Contracts` | Request/response contracts for the web API. |
| `Shuttle.Pigeon.Messages` | Messages for use with the Shuttle.Pigeon server. |

All the packages share one version and are released together.

## Transports

`Shuttle.Pigeon.Server` and `Shuttle.Pigeon.WebApi` register a Hopper transport for each transport configuration section that is present. The transport used for a queue is selected by the scheme of its URI, and the URI host selects the named transport (the child key of the section):

| Transport | Section | URI |
| --- | --- | --- |
| Azure Storage Queues | `Shuttle:Hopper:AzureStorageQueues:{name}` | `azuresq://{name}/{queue}` |
| RabbitMQ | `Shuttle:Hopper:RabbitMQ:{name}` | `rabbitmq://{name}/{queue}` |

At least one transport section is required. For Azure Storage Queues, when neither `StorageAccount` nor `ConnectionString` is set, the connection string named `{name}` is used.

Example using RabbitMQ:

```json
{
  "Shuttle": {
    "Hopper": {
      "RabbitMQ": {
        "local": {
          "Host": "localhost",
          "Username": "shuttle",
          "Password": "shuttle!"
        }
      },
      "Inbox": {
        "WorkTransportUri": "rabbitmq://local/pigeon-server-work",
        "DeferredTransportUri": "rabbitmq://local/pigeon-server-deferred",
        "ErrorTransportUri": "rabbitmq://local/pigeon-server-error"
      }
    }
  }
}
```

The WebApi `MessageRoutes` URIs must point at the same transport as the server's work queue.

## MailKit

E-mail may be sent over SMTP by adding the `Shuttle:Pigeon:MailKit` section:

```json
{
  "Shuttle": {
    "Pigeon": {
      "ValidateServerCertificate": true,
      "MailKit": {
        "Host": "mail.domain.com",
        "Port": 587,
        "DnsName": "*.provider.net",
        "Username": "noreply@domain.com",
        "Password": "<Password>",
        "SenderAddress": "noreply@domain.com",
        "SenderDisplayName": "<SenderDisplayName>"
      }
    }
  }
}
```

| Option | Description |
| --- | --- |
| `MailKit:DnsName` | Optional. The DNS name expected in the server certificate when it differs from `Host`. It must equal one of the names in the certificate, and the certificate must still be trusted. A value of `*` accepts any certificate. A `DnsName` message parameter takes precedence. |
| `ValidateServerCertificate` | Defaults to `true`. When `false` any server certificate is accepted, which exposes the mailbox credentials to interception. |
