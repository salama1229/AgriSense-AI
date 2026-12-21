using Microsoft.AspNetCore.Mvc;
using AgriSense.Services;
using System.Globalization;

namespace AgriSense.Areas.Readings.Controllers;
[Area("Readings"), ResponseCache(NoStore=true)]
public class DataController(IReadings readings,AccessDb db) : Controller
{
    [HttpGet("/api/readings")]
    public IActionResult Get(int hours = 24, bool csv = false,string? device=null)
    {
        if (hours is not (1 or 24 or 168)) return BadRequest();
        var allowed=db.Allowed(User);
        var requested=device??Request.Cookies["device"];
        var d=allowed.SingleOrDefault(d=>d.Id==requested);
        if(d==null && device!=null)return Forbid();
        d??=allowed.OrderBy(x=>x.Id).FirstOrDefault();
        if(d==null)return Forbid();
        var plant=db.UserTokens.Where(x=>x.UserId==User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value &&
            x.LoginProvider=="Plant" && x.Name==d.Id).Select(x=>x.Value).FirstOrDefault();
        var linked=db.Plants.SingleOrDefault(p=>p.DeviceId==d.Id && p.OwnerId==User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);
        plant=linked?.Name??plant;
        var since=Math.Max(linked?.Since??0,db.Bindings.Find(d.Id)?.Since??0);
        var snapshot=readings.For(d.Id);
        var latest=snapshot.Rows.LastOrDefault(r=>r.Time>=since);
        var from = DateTimeOffset.UtcNow.AddHours(-hours).ToUnixTimeMilliseconds();
        var rows = snapshot.Rows.Where(r => r.Time >= Math.Max(from,since)).ToArray();
        if (!csv) return Json(new {plant,device=d.Id,percent=d.Percent(latest?.Soil),snapshot.State,snapshot.Checked,rows,latest});
        var lines = rows.Select(r => FormattableString.Invariant($"{DateTimeOffset.FromUnixTimeMilliseconds(r.Time):O},{r.Temperature},{r.Humidity},{r.Soil}"));
        return File(System.Text.Encoding.UTF8.GetBytes("utc,temperature,humidity,soil_raw\r\n"+string.Join("\r\n",lines)), "text/csv", d.Id+".csv");
    }
}
