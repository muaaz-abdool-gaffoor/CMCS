using CMCSPrototype.Data;
using CMCSPrototype.Helpers;
using CMCSPrototype.Models;
using Microsoft.AspNetCore.Mvc;

namespace CMCSPrototype.Controllers
{
    public class AccountController : Controller
    {
        private readonly IUserService _userService;

        public AccountController(IUserService userService)
        {
            _userService = userService;
        }

        // GET: Account/Login
        [HttpGet]
        public IActionResult Login()
        {
            // If already logged in, redirect to home
            if (SessionHelper.IsLoggedIn(HttpContext.Session))
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.ErrorMessage = "Please enter both email and password.";
                return View();
            }

            var user = await _userService.AuthenticateAsync(email, password);

            if (user == null)
            {
                ViewBag.ErrorMessage = "Invalid email or password.";
                return View();
            }

            // Set simple session values
            SessionHelper.SetUserId(HttpContext.Session, user.UserId);
            SessionHelper.SetUserRole(HttpContext.Session, user.Role);
            SessionHelper.SetUserName(HttpContext.Session, $"{user.FirstName} {user.LastName}");

            // Update last login time
            await _userService.UpdateLastLoginAsync(user.UserId);

            // Redirect based on role
            return user.Role switch
            {
                UserRoles.HR => RedirectToAction("Dashboard", "HR"),
                UserRoles.Lecturer => RedirectToAction("SubmitClaim", "Lecturer"),
                UserRoles.Coordinator => RedirectToAction("PendingClaims", "Coordinator"),
                UserRoles.Manager => RedirectToAction("PendingApproval", "Manager"),
                _ => RedirectToAction("Index", "Home")
            };
        }

        // GET: Account/Logout
        public IActionResult Logout()
        {
            SessionHelper.ClearSession(HttpContext.Session);
            return RedirectToAction("Login");
        }

        // GET: Account/AccessDenied
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}