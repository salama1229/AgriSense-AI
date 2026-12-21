using Microsoft.AspNetCore.Mvc;
namespace AgriSense.Areas.Readings.Controllers;
[Area("Readings")]
public class HomeController : Controller
{
    [HttpGet("/readings")]
    public IActionResult Index() => View();
}
