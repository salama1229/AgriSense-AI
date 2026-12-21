using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Threading.RateLimiting;
using System.Security.Claims;

namespace AgriSense.Services;

public class Device
{
    public required string Id {get;set;}
    public required string Name {get;set;}
    public bool Enabled {get;set;} = true;
    public int? Dry {get;set;}
    public int? Wet {get;set;}
    public int Version {get;set;}
    public string? UpdatedBy {get;set;}
    public DateTime? UpdatedUtc {get;set;}
    public double? Percent(double? raw) =>
        raw is >=0 and <=4095 && Dry is int d && Wet is int w && d!=w
        ? Math.Round(Math.Clamp((raw.Value-d)*100/(w-d),0,100),1) : null;
}
public class AccessDb(DbContextOptions<AccessDb> options):IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Binding> Bindings=>Set<Binding>();
    public DbSet<Plant> Plants=>Set<Plant>();
    public DbSet<Device> Devices => Set<Device>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Binding>().HasKey(x=>x.DeviceId);
        b.Entity<Plant>().HasIndex(x=>x.DeviceId).IsUnique();
        b.Entity<Device>().Property(d=>d.Version).IsConcurrencyToken();
        b.Entity<Device>().HasData(new Device{Id="esp32-garden", Name="ESP32 Garden"});
    }
    public IQueryable<Device> Allowed(ClaimsPrincipal user)
    {
        var q=Devices.Where(d=>d.Enabled);

        var id=user.FindFirstValue(ClaimTypes.NameIdentifier);
        return q.Where(d=>Bindings.Any(b=>b.DeviceId==d.Id && b.OwnerId==id));
    }
}
public static class Access
{
    public static string Folder {get; internal set;} =Path.Combine(Environment.GetEnvironmentVariable("AGRISENSE_TEST")=="1" ? Environment.GetEnvironmentVariable("LOCALAPPDATA")! : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AgriSense",Environment.GetEnvironmentVariable("AGRISENSE_TEST")=="1"?"Test":"Web");
    public static void Configure(IServiceCollection services)
    {
        Directory.CreateDirectory(Folder);
        services.AddDbContext<AccessDb>(o=>o.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder{DataSource=Path.Combine(Folder,"accounts.db")}.ToString()));
        services.AddIdentity<IdentityUser,IdentityRole>(o=>{
            o.SignIn.RequireConfirmedEmail=true;
            o.User.RequireUniqueEmail=true;
            o.Password.RequiredLength=12;
            o.Password.RequireDigit=true;
            o.Password.RequireLowercase=true;
            o.Password.RequireUppercase=true;
            o.Password.RequireNonAlphanumeric=true;
            o.Lockout.MaxFailedAccessAttempts=5;
            o.Lockout.DefaultLockoutTimeSpan=TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<AccessDb>().AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(o=>o.TokenLifespan=TimeSpan.FromMinutes(30));
        services.AddScoped<OtpService>();
        services.AddScoped<Pairing>();
        services.AddAntiforgery(o=>o.Cookie.SecurePolicy=CookieSecurePolicy.Always);
        services.Configure<SecurityStampValidatorOptions>(o=>o.ValidationInterval=TimeSpan.Zero);
        services.ConfigureApplicationCookie(o=>{
            o.Cookie.Name="AgriSense.Session";
            o.Cookie.HttpOnly=true;
            o.Cookie.SameSite=SameSiteMode.Strict;
            o.Cookie.SecurePolicy=CookieSecurePolicy.Always;
            o.LoginPath="/account/login";
            o.ExpireTimeSpan=TimeSpan.FromMinutes(45);
            o.Events.OnRedirectToAccessDenied=c=>{c.Response.StatusCode=403;return Task.CompletedTask;};
            o.Events.OnRedirectToLogin=c=>{
                if(c.Request.Path.StartsWithSegments("/api")||c.Request.Path.StartsWithSegments("/station"))c.Response.StatusCode=401;
                else c.Response.Redirect("/account/login"+QueryString.Create("returnUrl",c.Request.Path.ToString()+c.Request.QueryString));
                return Task.CompletedTask;
            };
        });
        services.AddAuthorization(o=>o.FallbackPolicy=new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        services.AddRateLimiter(o=>{
            o.RejectionStatusCode=429;
            o.GlobalLimiter=PartitionedRateLimiter.Create<HttpContext,string>(c=>{
                var pair=c.Request.Path.StartsWithSegments("/devices/pair");
                var otp=(c.Request.Path.StartsWithSegments("/account") && c.Request.Path!="/account/login" && c.Request.Path!="/account/logout") && HttpMethods.IsPost(c.Request.Method);
                var login=c.Request.Path=="/account/login" && HttpMethods.IsPost(c.Request.Method);
                return RateLimitPartition.GetFixedWindowLimiter((pair?"pair":otp?"otp:"+c.Request.Path.Value!.ToLowerInvariant():login?"login":"site")+c.Connection.RemoteIpAddress,
                    _=>new FixedWindowRateLimiterOptions{PermitLimit=pair||otp?5:login?10:600,Window=TimeSpan.FromMinutes(1)});
            });
        });
    }
    public static async Task Initialize(IServiceProvider services)
    {
        using var scope=services.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<AccessDb>();
        await db.Database.EnsureCreatedAsync();
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS Bindings(DeviceId TEXT PRIMARY KEY,OwnerId TEXT NOT NULL,Since INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS Plants(Id TEXT PRIMARY KEY,OwnerId TEXT NOT NULL,Name TEXT NOT NULL,Species TEXT,DeviceId TEXT,Since INTEGER NOT NULL);
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Plants_DeviceId ON Plants(DeviceId);
            """);

    }
}
