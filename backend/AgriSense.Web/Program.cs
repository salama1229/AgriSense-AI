using AgriSense.Services;
using Microsoft.AspNetCore.DataProtection;
var builder = WebApplication.CreateBuilder(args);
var azureHost = Environment.GetEnvironmentVariable("WEBSITE_HOSTNAME");
var onAzure = !string.IsNullOrWhiteSpace(azureHost);
if(onAzure && (Uri.CheckHostName(azureHost) != UriHostNameType.Dns ||
    !azureHost!.EndsWith(".azurewebsites.net",StringComparison.OrdinalIgnoreCase)))
    throw new InvalidOperationException("Unexpected Azure App Service hostname.");
var smarterAsp = Environment.GetEnvironmentVariable("AGRISENSE_SMARTERASP")=="1";
var hosted = onAzure || smarterAsp || Environment.GetEnvironmentVariable("AGRISENSE_HOSTED")=="1";
var domain = onAzure ? azureHost!.ToLowerInvariant() : smarterAsp ? "agrisenseai-001-site1.ftempurl.com" : "agrisenseai.runasp.net";
if(hosted){
    if(Environment.GetEnvironmentVariable("AGRISENSE_TEST")=="1") throw new InvalidOperationException("Test mode disabled on hosting.");
    Access.Folder=onAzure
        ? Path.Combine(Environment.GetEnvironmentVariable("HOME") ?? throw new InvalidOperationException("Missing App Service HOME"),"data","AgriSense")
        : Path.Combine(builder.Environment.ContentRootPath,"App_Data");
    builder.Services.AddDataProtection().PersistKeysToFileSystem(Directory.CreateDirectory(Path.Combine(Access.Folder,"keys")));
}
builder.Services.AddHsts(o=>o.MaxAge=TimeSpan.FromDays(30));
Access.Configure(builder.Services);
builder.Services.AddDataProtection().SetApplicationName("AgriSense.Web");
builder.Services.AddControllersWithViews(o=>o.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddSingleton<AgriSense.Services.IStationService, AgriSense.Services.StationService>();
builder.Services.AddSignalR();
builder.Services.AddSingleton<AgriSense.Services.StationMonitor>();
builder.Services.AddSingleton<AgriSense.Services.IReadings>(s => s.GetRequiredService<AgriSense.Services.StationMonitor>());
builder.Services.AddHostedService(s => s.GetRequiredService<AgriSense.Services.StationMonitor>());
var app = builder.Build();

await Access.Initialize(app.Services);
app.Use(async (context, next) =>
{
    var req = context.Request;
    if ((hosted ? req.Host.Host != domain :
        context.Connection.RemoteIpAddress is not {} ip || !System.Net.IPAddress.IsLoopback(ip)
        || req.Host.Host is not ("localhost" or "127.0.0.1"))
        || (req.Headers.Origin.Count > 0 && req.Headers.Origin.ToString() != $"{req.Scheme}://{req.Host}"))
    {
        context.Response.StatusCode = 403;
        return;
    }
    if(!req.IsHttps){
        context.Response.Redirect((hosted?"https://"+domain:"https://localhost:7217")+req.PathBase+req.Path+req.QueryString);
        return;
    }
    context.Response.Headers.ContentSecurityPolicy = $"default-src 'self'; connect-src 'self' wss://{(hosted?domain:"localhost:7217")}; frame-ancestors 'none'; object-src 'none'; base-uri 'none'";
    context.Response.Headers["X-Content-Type-Options"]="nosniff";
    context.Response.Headers["Referrer-Policy"]="same-origin";
    context.Response.Headers.CacheControl="no-store";
    await next();
});
app.UseHsts();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.MapHub<AgriSense.Services.StationHub>("/station",o=>o.CloseOnAuthenticationExpiration=true).RequireAuthorization();

app.Run();
