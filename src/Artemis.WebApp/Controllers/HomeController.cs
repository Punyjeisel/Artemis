using Artemis.Application.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Artemis.WebApp.Controllers;

[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class HomeController : Controller
{
    [AllowAnonymous]
    public IActionResult Index()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Account");
        }

        if (User.IsInRole(Roles.Administrador)) return RedirectToAction(nameof(Administrador));
        if (User.IsInRole(Roles.Cajero)) return RedirectToAction(nameof(Cajero));
        if (User.IsInRole(Roles.Cliente)) return RedirectToAction(nameof(Cliente));
        return RedirectToAction("AccessDenied", "Account");
    }

    [Authorize(Roles = Roles.Administrador)]
    public IActionResult Administrador() => Dashboard(Roles.Administrador);

    [Authorize(Roles = Roles.Cajero)]
    public IActionResult Cajero() => Dashboard(Roles.Cajero);

    [Authorize(Roles = Roles.Cliente)]
    public IActionResult Cliente() => Dashboard(Roles.Cliente);

    private IActionResult Dashboard(string role)
    {
        ViewData["Role"] = role;
        return View("Index");
    }
}
