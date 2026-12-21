using AgriSense.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace AgriSense.Areas.Plants.Controllers;

[Area("Plants")]
public class HomeController(AccessDb db):Controller
{
    private string Owner=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet("/plants")]
    public IActionResult Index()
    {
        ViewBag.Devices=db.Allowed(User).OrderBy(d=>d.Name).ToList();
        return View(db.Plants.Where(p=>p.OwnerId==Owner).OrderBy(p=>p.Name).ToList());
    }

    [HttpPost("/plants/save")]
    public async Task<IActionResult> Save(string? id,string name,string? species,string? device){
        if(string.IsNullOrWhiteSpace(name)||name.Length>60||species?.Length>60)return BadRequest();
        await using var tx=await db.Database.BeginTransactionAsync();
        var plant=id==null?new Plant{OwnerId=Owner,Name=name}:db.Plants.SingleOrDefault(p=>p.Id==id&&p.OwnerId==Owner);
        if(plant==null)return Forbid();
        if(device!=null){
            if(!db.Allowed(User).Any(d=>d.Id==device))return Forbid();
            if(db.Plants.Any(p=>p.DeviceId==device&&p.Id!=plant.Id))return Redirect("/plants?busy=1");
        }
        if(id==null)db.Plants.Add(plant);
        plant.Name=name.Trim();
        plant.Species=species?.Trim();
        if(plant.DeviceId!=device)plant.Since=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        plant.DeviceId=device;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return Redirect("/plants");
    }

    [HttpPost("/plants/name")]
    public async Task<IActionResult> Name(string id,string name)
    {
        if(!db.Allowed(User).Any(d=>d.Id==id))return Forbid();
        if(string.IsNullOrWhiteSpace(name)||name.Length>60)return BadRequest();
        var item=await db.UserTokens.FindAsync(Owner,"Plant",id);
        if(item==null)
        {
            item=new IdentityUserToken<string>{UserId=Owner,LoginProvider="Plant",Name=id};
            db.UserTokens.Add(item);
        }
        item.Value=name.Trim();
        await db.SaveChangesAsync();
        return Redirect("/plants");
    }
}
