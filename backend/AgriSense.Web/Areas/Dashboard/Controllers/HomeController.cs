using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AgriSense.Services;

namespace AgriSense.Areas.Dashboard.Controllers;

[Area("Dashboard")]
public class HomeController(IStationService station) : Controller
{
    [AllowAnonymous, HttpGet("/")]
    public IActionResult Welcome() => View();

    [HttpGet("/dashboard")]
    public IActionResult Index() => View(station.Sensors);
}
