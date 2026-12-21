using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace AgriSense.Services;

public class Binding
{
    public required string DeviceId {get;set;}
    public required string OwnerId {get;set;}
    public long Since {get;set;}
}
public class Plant
{
    public string Id {get;set;}=Guid.NewGuid().ToString("N");
    public required string OwnerId {get;set;}
    public required string Name {get;set;}
    public string? Species {get;set;}
    public string? DeviceId {get;set;}
    public long Since {get;set;}
}
public class Pairing(AccessDb db,ILogger<Pairing> logger)
{
    public async Task<string?> FindBoard(string code,CancellationToken cancel)
    {
        if(code==null||!Regex.IsMatch(code,@"\A[0-9a-fA-F]{32}\z"))return null;
        var digest=Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(code.ToLowerInvariant()))).ToLowerInvariant();
        if(Environment.GetEnvironmentVariable("AGRISENSE_TEST")=="1")
            return digest==Environment.GetEnvironmentVariable("TEST_BOARD_DIGEST")?"esp-"+digest[..32]:null;
        var token=InfluxCloud.ReadToken;
        if(string.IsNullOrWhiteSpace(token))return null;
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(12));
        try {
            var flux=$"""
                from(bucket: "AI")
                  |> range(start: -10m)
                  |> filter(fn: (r) => r._measurement == "agrisense_pairing" and r._field == "proof" and r._value == "{digest}")
                  |> limit(n: 1)
                """;
            foreach(var row in await InfluxCloud.Query(flux,token,timeout.Token))
                if(row.TryGetValue("device",out var id) && Regex.IsMatch(id,@"\Aesp-[0-9a-f]{32}\z"))return id;
        }catch(Exception e) when(!cancel.IsCancellationRequested){
            logger.LogWarning("Pairing lookup unavailable ({Type})",e.GetType().Name);
        }
        return null;
    }
    public async Task<bool> Claim(string id,string owner,string name)
    {
        await using var tx=await db.Database.BeginTransactionAsync();
        if(await db.Devices.AnyAsync(d=>d.Id==id))return false;
        db.Devices.Add(new Device{Id=id,Name=name});
        db.Bindings.Add(new Binding{DeviceId=id,OwnerId=owner,Since=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()});
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }
}
