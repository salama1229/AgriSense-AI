using Microsoft.AspNetCore.Mvc;
namespace AgriSense.Areas.Analytics.Controllers;
[Area("Analytics")]
public class HomeController : Controller
{
    [HttpGet("/analytics")]
    public IActionResult Index() => View();
}
