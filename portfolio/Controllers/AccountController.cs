using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using portfolio.Models;

namespace portfolio.Controllers;

// Sign in and sign out of the EDITOR side (extra credit).
// The password is read from User Secrets ("Editor:Password"), so it is never in the repository.
public class AccountController : Controller
{
    private readonly IConfiguration _configuration;

    public AccountController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    // GET /Account/Login?ReturnUrl=/ManageCourses
    public IActionResult Login(string? returnUrl)
    {
        return View(new LoginForm { ReturnUrl = returnUrl });
    }

    // POST /Account/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        string? realPassword = _configuration["Editor:Password"];
        if (string.IsNullOrEmpty(realPassword))
        {
            ModelState.AddModelError("", "No editor password is set yet. Run: dotnet user-secrets set \"Editor:Password\" \"your-password\"");
            return View(form);
        }

        // Compare the two passwords in constant time (a safe habit for passwords).
        bool same = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(form.Password), Encoding.UTF8.GetBytes(realPassword));
        if (!same)
        {
            ModelState.AddModelError("Password", "Wrong password.");
            return View(form);
        }

        // Signed in: the cookie says "this browser is the editor".
        var identity = new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.Name, "editor") },
            CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        // Only go back to a page of THIS website.
        if (!string.IsNullOrEmpty(form.ReturnUrl) && Url.IsLocalUrl(form.ReturnUrl))
        {
            return Redirect(form.ReturnUrl);
        }
        return RedirectToAction("Index", "ManageCourses");
    }

    // POST /Account/Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }
}
