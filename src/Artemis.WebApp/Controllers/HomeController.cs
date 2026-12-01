using Microsoft.AspNetCore.Mvc;

namespace Artemis.WebApp.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
}
