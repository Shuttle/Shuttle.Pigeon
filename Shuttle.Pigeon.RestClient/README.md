# Shuttle.Pigeon.RestClient

```
PM> Install-Package Shuttle.Pigeon.RestClient
```

## Configuration

```c#
var configuration = 
    new ConfigurationBuilder()
        .AddJsonFile("appsettings.json")
        .Build();

services.AddPigeonClient(options =>
{
    options.BaseAddress = new Uri("__BaseAddress__");

    // or bind from configuration
    configuration
        .GetSection(PigeonClientOptions.SectionName)
        .Bind(options);

    // optionally, configure each request, e.g. to add an authorization header
    options.ConfigureHttpRequestAsync = (request, serviceProvider) => Task.CompletedTask;
});
```

The default JSON settings structure is as follows:

```json
{
  "Shuttle": {
    "Pigeon": {
      "Client": {
        "BaseAddress": "__BaseAddress__"
      }
    }
  }
}
```