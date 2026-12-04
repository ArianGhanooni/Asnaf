using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Cloudland.APM.DataBaseContext;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<APMDBContext>
{
    public APMDBContext CreateDbContext(string[] args)
    {
        Cloudland.APM.Models.Configuration.EnvLoader.Load();
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings:DefaultConnection")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");

        if (string.IsNullOrEmpty(connectionString))
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: true)
                .Build();
            connectionString = configuration.GetConnectionString("DefaultConnection") 
                ?? configuration.GetConnectionString("APMConnectionString");
        }

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Connection string 'DefaultConnection' is required in .env.");
        }

        var builder = new DbContextOptionsBuilder<APMDBContext>();
        builder.UseSqlServer(connectionString);
        return new APMDBContext(builder.Options);
    }
}