using Audit.Core;
using Audit.EntityFramework;
using Cloudland.APM.DatabaseConfiguration;
using Cloudland.APM.Models;
using Cloudland.Asnaf.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Cloudland.APM.DataBaseContext;

public sealed class APMDBContext : AuditDbContext
{
    private readonly ILogger<APMDBContext>? _logger;
    private readonly Guid? CustomerId;
    public APMDBContext(DbContextOptions options) : base(options)
    {
        CustomerId ??= Guid.Empty;
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    public APMDBContext(DbContextOptions options, ILogger<APMDBContext> logger) : this(options)
    {
        _logger = logger;
    }

    public APMDBContext(
        DbContextOptions options,
        IHttpContextAccessor httpContextAccessor,
        IConfigurationRoot configuration,
        ILogger<APMDBContext> logger) : this(options, logger) // این سازنده، سازنده قبلی را صدا می‌زند که _logger را مقداردهی می‌کند.
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        string? customerIdHeader = httpContextAccessor.HttpContext?.Request.Headers["CustomerID"];
        if (Guid.TryParse(customerIdHeader, out Guid parsedGuid))
        {
            CustomerId = parsedGuid;
        }
        else
        {
            CustomerId = Guid.Empty; 
            _logger?.LogWarning("Customer ID header was missing or invalid: '{CustomerIdHeader}'.", customerIdHeader);
        }
    }

    public DbSet<Constant> Constants { get; set; }
    public DbSet<ConstantRecursive> ConstantRecursives { get; set; }
    public DbSet<UserConstantPermission> UserConstantPermissions { get; set; }

    public DbSet<BaseProfile> BaseProfiles { get; set; }
    public DbSet<Union> Unions { get; set; }
    public DbSet<UserInspector> UserInspectors { get; set; }
    public DbSet<UserUnion> UserUnions { get; set; }
    public DbSet<UserRoom> UserRooms { get; set; }
    public DbSet<UserAdmin> UserAdmins { get; set; }
    public DbSet<Shop> Shops { get; set; }
    public DbSet<Mission> Missions { get; set; }
    public DbSet<MissionAllowedNeighborhood> MissionAllowedNeighborhoods { get; set; }
    public DbSet<Trace> Traces { get; set; }
    public DbSet<Transaction> Transactions { get; set; }


    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        if (!optionsBuilder.IsConfigured)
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

            optionsBuilder.UseSqlServer(connectionString, sql =>
                sql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery));
        }

        optionsBuilder.EnableSensitiveDataLogging();
        optionsBuilder.EnableDetailedErrors();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new ConstantRecursiveConfiguration());
        modelBuilder.ApplyConfiguration(new ConstantConfiguration());

        modelBuilder.ApplyConfiguration(new BaseProfileConfiguration());
        modelBuilder.ApplyConfiguration(new UnionConfiguration());
        modelBuilder.ApplyConfiguration(new UserInspectorConfiguration());
        modelBuilder.ApplyConfiguration(new UserUnionConfiguration());
        modelBuilder.ApplyConfiguration(new UserRoomConfiguration());
        modelBuilder.ApplyConfiguration(new UserAdminConfiguration());
        modelBuilder.ApplyConfiguration(new ShopConfiguration());
        modelBuilder.ApplyConfiguration(new MissionConfiguration());
        modelBuilder.ApplyConfiguration(new MissionAllowedNeighborhoodConfiguration());
        modelBuilder.ApplyConfiguration(new TraceConfiguration());
        modelBuilder.ApplyConfiguration(new TransactionConfiguration());

        // مدیریت ایمن فراخوانی GetMethod برای GetConstantsRecursive
        var getConstantsRecursiveMethod = typeof(APMDBContext)
            .GetMethod(nameof(GetConstantsRecursive), [typeof(Guid)]);
        if (getConstantsRecursiveMethod == null)
        {
            throw new InvalidOperationException($"Method '{nameof(GetConstantsRecursive)}' not found on '{nameof(APMDBContext)}'. Ensure its signature matches.");
        }
        modelBuilder.HasDbFunction(getConstantsRecursiveMethod)
            .HasName("GetConstantsRecursive");

        // مدیریت ایمن فراخوانی GetMethod برای GetConstantsRecursiveWithPermissions
        var getConstantsRecursiveWithPermissionsMethod = typeof(APMDBContext)
            .GetMethod(
                nameof(GetConstantsRecursiveWithPermissions),
                [typeof(Guid), typeof(Guid?), typeof(string), typeof(string)]
            );
        if (getConstantsRecursiveWithPermissionsMethod == null)
        {
            throw new InvalidOperationException($"Method '{nameof(GetConstantsRecursiveWithPermissions)}' not found on '{nameof(APMDBContext)}'. Ensure its signature matches.");
        }
        modelBuilder.HasDbFunction(getConstantsRecursiveWithPermissionsMethod)
            .HasName("GetConstantsRecursiveWithPermissions");
    }

    public override void OnScopeCreated(IAuditScope auditScope)
    {
        Database.BeginTransaction();
    }

    public override void OnScopeSaving(IAuditScope auditScope)
    {
        try
        {
            Database.CurrentTransaction?.Commit();
        }
        catch (Exception ex)
        {
            // اضافه کردن بررسی null قبل از استفاده از _logger
            _logger?.LogError("Database Error :{Error}", ex);
            Database.CurrentTransaction?.Rollback();
            throw;
        }
    }

    public IQueryable<ConstantRecursive> GetConstantsRecursive(Guid ConstantRootId)
    {
        return FromExpression(() => GetConstantsRecursive(ConstantRootId));
    }

    public IQueryable<ConstantRecursive> GetConstantsRecursiveWithPermissions(Guid ConstantRootId, Guid? UserId,
        string? RoleId, string? GroupId)
    {
        return FromExpression(() => GetConstantsRecursiveWithPermissions(ConstantRootId, UserId, RoleId, GroupId));
    }
}
