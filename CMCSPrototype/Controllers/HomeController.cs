using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CMCSPrototype.Models;
using CMCSPrototype.Helpers;

namespace CMCSPrototype.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        // Check if user is logged in
        if (!SessionHelper.IsLoggedIn(HttpContext.Session))
        {
            return RedirectToAction("Login", "Account");
        }

        // Redirect based on role
        var role = SessionHelper.GetUserRole(HttpContext.Session);
        return role switch
        {
            UserRoles.HR => RedirectToAction("Dashboard", "HR"),
            UserRoles.Lecturer => RedirectToAction("SubmitClaim", "Lecturer"),
            UserRoles.Coordinator => RedirectToAction("PendingClaims", "Coordinator"),
            UserRoles.Manager => RedirectToAction("PendingApproval", "Manager"),
            _ => View() // Fallback to default view
        };
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}