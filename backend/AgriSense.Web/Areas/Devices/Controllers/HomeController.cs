using System.Security.Claims;
using AgriSense.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
namespace AgriSense.Areas.Devices.Controllers;

[Area("Devices")]
public class HomeController(AccessDb db):Controller
{
    private string Owner=>User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    [HttpGet("/devices")]
    public IActionResult Index(){
        ViewBag.Owned=db.Bindings.Where(b=>b.OwnerId==Owner).Select(b=>b.DeviceId).ToHashSet();
        return View(db.Allowed(User).ToList());
    }
    [HttpPost("/devices/pair")]
    public async Task<IActionResult> Pair([FromServices] Pairing pairing,[FromForm]string code,string name,CancellationToken cancel){
        if(string.IsNullOrWhiteSpace(name)||name.Length>60)return BadRequest();
        var id=await pairing.FindBoard(code?.Trim()??"",cancel);
        if(id==null||!await pairing.Claim(id,Owner,name.Trim()))return Redirect("/devices?failed=1");
        return Redirect("/plants?paired=1");
    }

    [HttpPost("/devices/select")]
    public IActionResult SelectDevice(string id){
        if(!db.Allowed(User).Any(d=>d.Id==id))return Forbid();
        Response.Cookies.Append("device",id,new CookieOptions{HttpOnly=true,SameSite=SameSiteMode.Strict,Secure=Request.IsHttps});
        return Redirect("/");
    }
    [HttpPost("/devices/calibrate")]
    public async Task<IActionResult> Calibrate(string id,int? dry,int? wet,int? version,bool reset)
    {
        var d=db.Allowed(User).SingleOrDefault(x=>x.Id==id);
        if(d==null)return Forbid();
        if(!db.Bindings.Any(b=>b.DeviceId==id&&b.OwnerId==Owner))return Forbid();
        if(version!=d.Version)return Conflict();
        if(!reset&&(!ModelState.IsValid||dry is not (>=0 and <=4095)||wet is not (>=0 and <=4095)||dry==wet))return BadRequest();
        d.Dry=reset?null:dry;
        d.Wet=reset?null:wet;
        return await Commit(d);
    }
    async Task<IActionResult> Commit(Device d){
        d.Version++;
        d.UpdatedBy=User.Identity!.Name;
        d.UpdatedUtc=DateTime.UtcNow;
        try{await db.SaveChangesAsync();}
        catch(DbUpdateConcurrencyException){return Conflict();}
        return Redirect("/devices");
    }
}
