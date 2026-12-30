using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Shuttle.Pigeon.SqlServer;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PigeonDbContext>
{
    public PigeonDbContext CreateDbContext(string[] args)
    {
        /*
            Either specify the connection string as an application argument:

                dotnet ef database update -- --connection "<connection-string>"

            or right-click on `Shuttle.Pigeon.SqlServer` and select `Manage User Secrets`:

                {
                  "Shuttle": {
                    "Pigeon": {
                      "SqlServer": {
                        "ConnectionString": "Data Source=.;Initial Catalog=Pigeon;user id=<user>;password=<password>;TrustServerCertificate=true"
                      }
                    }
                  }
                }
        */

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<DesignTimeDbContextFactory>()
            .AddCommandLine(args, new Dictionary<string, string>
            {
                ["--connection"] = $"{PigeonSqlServerOptions.SectionName}:{nameof(PigeonSqlServerOptions.ConnectionString)}"
            })
            .Build();

        var options = configuration.GetSection(PigeonSqlServerOptions.SectionName).Get<PigeonSqlServerOptions>()
                      ?? throw new InvalidOperationException($"Could not find a section called '{PigeonSqlServerOptions.SectionName}' in the configuration.");

        var optionsBuilder = new DbContextOptionsBuilder<PigeonDbContext>();

        optionsBuilder.UseSqlServer(options.ConnectionString, builder => builder.MigrationsHistoryTable("__EFMigrationsHistory", "pigeon"));

        return new(Options.Create(options), optionsBuilder.Options);
    }
}
