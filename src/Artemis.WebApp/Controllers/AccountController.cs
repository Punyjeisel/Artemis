using Artemis.Application.Enums;
using Artemis.Application.Interface.Authentication;
using Artemis.WebApp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Artemis.WebApp.Controllers;

[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class AccountController(IWebAuthenticationService authentication) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login()
    {
        return User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Home")
            : View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await authentication.SignInAsync(model.UserName, model.Password);
        if (result.Status == WebLoginStatus.Success)
        {
            return RedirectToAction("Index", "Home");
        }

        var message = result.Status switch
        {
            WebLoginStatus.Inactive =>
                "Su cuenta se encuentra inactiva. Debe activar su cuenta mediante el enlace "
                + "enviado a su correo electrónico registrado para poder acceder al sistema.",
            WebLoginStatus.ChannelNotAllowed =>
                "Este usuario no tiene permisos para acceder a la aplicación web.",
            WebLoginStatus.LockedOut =>
                "Su cuenta está bloqueada temporalmente. Inténtelo más tarde.",
            _ => "Los datos de acceso son inválidos."
        };
        ModelState.AddModelError(string.Empty, message);
        // Never render or retain the submitted password in form values.
        ModelState.Remove(nameof(model.Password));
        model.Password = "";
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await authentication.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
