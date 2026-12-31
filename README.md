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

`Shuttle.Pigeon.Server` and `Shuttle.Pigeon.WebApi` do not reference any Hopper transport. Transports are loaded when the application starts, using [Shuttle.Hopper.Plugins](https://github.com/Shuttle/Shuttle.Hopper/blob/master/Shuttle.Hopper.Plugins/README.md), so any transport that supports it may be used without changing Shuttle.Pigeon.

Each transport requires its binaries and a settings file, whose names are case-sensitive on Linux:

| Location | Contents |
| --- | --- |
| `{TRANSPORTS_FOLDER}/{transport}` | The binaries of the transport. The `TRANSPORTS_FOLDER` environment variable is optional and defaults to the `transports` folder of the application. |
| `{CONFIGURATION_FOLDER}/Shuttle.Hopper.{transport}.settings.json` | The settings of the transport, next to `appsettings.json`. A transport is only loaded when this file exists, and at least one is required. |

The transport used for a queue is selected by the scheme of its URI, and the URI host selects the child key of `Options`. For example, the following `Shuttle.Hopper.RabbitMQ.settings.json` is used by `rabbitmq://local/{queue}`:

```json
{
  "Options": {
    "local": {
      "Host": "localhost",
      "Username": "shuttle",
      "Password": "shuttle!"
    }
  }
}
```

The URIs are specified in `appsettings.json`:

```json
{
  "Shuttle": {
    "Hopper": {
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

Any option may be overridden in the `Shuttle:Hopper:Transports:{transport}:Options` section of the application's configuration, for example using an environment variable:

```text
Shuttle__Hopper__Transports__RabbitMQ__Options__local__Password
```

### Adding a transport

The Docker images contain the `AzureStorageQueues` and `RabbitMQ` transports. Any other transport is downloaded once, when the deployment is prepared, using the [`get-transport.ps1`](.package/get-transport.ps1) script. No code is required and nothing is downloaded when the applications run:

```powershell
./get-transport.ps1 -Package Shuttle.Hopper.Kafka -Version 24.0.0-rc.1 -Runtime linux-x64
```

The script requires PowerShell, the .NET SDK and access to the NuGet sources. It creates a `transports/Kafka` folder, which can be included in an image that is based on that of Shuttle.Pigeon:

```dockerfile
FROM shuttle/pigeon-server:{version}

COPY ./transports/ /opt/shuttle.pigeon.server/transports/
```

The folder for the web API is `/opt/shuttle.pigeon.webapi/transports/`. The folder of a transport may also be mounted instead. In both cases the settings are provided in `{CONFIGURATION_FOLDER}/Shuttle.Hopper.Kafka.settings.json`.

### Development

The launch profiles use the `transports` folder in the root of the repository, which is not under source control. The `RabbitMQ` transport is active by default, so it has to be downloaded before the applications are run, and again when its version changes:

```powershell
./.package/get-transport.ps1 -Package Shuttle.Hopper.RabbitMQ -Version 24.0.0-rc.1
```

To use Azure Storage Queues instead, download `Shuttle.Hopper.AzureStorageQueues`, rename `Shuttle.Hopper.AzureStorageQueues.settings.inactive.json` in both projects to `Shuttle.Hopper.AzureStorageQueues.settings.json`, and use the `azuresq` URIs in `appsettings.json`. The `Shuttle.Hopper.RabbitMQ.settings.json` files may be renamed in the same way when that transport is not required.

### Upgrading to 4.0.0

The `Shuttle:Hopper:AzureStorageQueues` and `Shuttle:Hopper:RabbitMQ` sections of `appsettings.json` are no longer used, nor is the connection string with the name of an Azure Storage Queues transport. Move these to the settings file of the transport, and any overrides, such as user secrets, to `Shuttle:Hopper:Transports:{transport}:Options`. The applications do not start without a settings file.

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
| `MailKit:Username` | Optional. When empty, no authentication takes place, e.g. for a local mail catcher or an internal relay. A `Password` is required when it is specified. |
| `MailKit:AllowConnectionParameters` | Defaults to `true`, where the `Host`, `Port`, `DnsName`, `Username` and `Password` parameters of a message take precedence over the options. When `false` these parameters are ignored, so that every MailKit message is sent to the configured `Host`. |
| `ValidateServerCertificate` | Defaults to `true`. When `false` any server certificate is accepted, which exposes the mailbox credentials to interception. |

### Local testing

E-mail may be captured locally, rather than delivered, using a mail catcher such as [Mailpit](https://mailpit.axllent.org). The ports are only published on the local machine:

```powershell
docker run -d --name mailpit -p 127.0.0.1:1025:1025 -p 127.0.0.1:8025:8025 axllent/mailpit
```

Specify the options for `Shuttle.Pigeon.Server`, for example using user secrets:

```json
{
  "Shuttle": {
    "Pigeon": {
      "MailKit": {
        "Host": "localhost",
        "Port": 1025,
        "Username": "",
        "Password": "",
        "SenderAddress": "noreply@example.test",
        "SenderDisplayName": "Local",
        "AllowConnectionParameters": false
      }
    }
  }
}
```

Set `AllowConnectionParameters` to `false`, since a message with a `Host` parameter would otherwise still be sent to that host. The option only applies to MailKit: a message that is sent using Postmark or SendGrid is delivered, so `mailKit` should be the only sender that is configured.

When the server runs in a container, `localhost` refers to that container. Connect Mailpit to the network of the server and use `mailpit` as the `Host`:

```powershell
docker network connect {network} mailpit
```

The captured messages are available at `http://localhost:8025`, and may be queried by a test:

```text
GET http://localhost:8025/api/v1/search?query=to:recipient@example.test
GET http://localhost:8025/api/v1/message/{id}
```

Messages are sent asynchronously, so a test that sends through the server should repeat the search until the message arrives or a timeout expires.
