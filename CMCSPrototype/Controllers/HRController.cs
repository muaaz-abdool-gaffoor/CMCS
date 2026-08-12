using Microsoft.AspNetCore.Mvc;
using CMCSPrototype.Data;
using CMCSPrototype.Models;
using CMCSPrototype.Helpers;

namespace CMCSPrototype.Controllers
{
    public class HRController : Controller
    {
        private readonly IUserService _userService;
        private readonly IClaimService _claimService;

        public HRController(IUserService userService, IClaimService claimService)
        {
            _userService = userService;
            _claimService = claimService;
        }

        // Check if user is logged in and is HR
        private bool CheckAccess()
        {
            if (!SessionHelper.IsLoggedIn(HttpContext.Session))
            {
                return false;
            }

            var role = SessionHelper.GetUserRole(HttpContext.Session);
            return role == UserRoles.HR;
        }

        // GET: HR/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var users = await _userService.GetAllUsersAsync();
            var claims = await _claimService.GetAllClaimsAsync();

            ViewBag.TotalUsers = users.Count;
            ViewBag.TotalLecturers = users.Count(u => u.Role == UserRoles.Lecturer);
            ViewBag.TotalClaims = claims.Count;
            ViewBag.ApprovedClaims = claims.Count(c => c.Status == ClaimStatus.Approved);
            ViewBag.PendingClaims = claims.Count(c => c.Status == ClaimStatus.PendingVerification || c.Status == ClaimStatus.PendingApproval);
            ViewBag.TotalPayments = claims.Where(c => c.Status == ClaimStatus.Approved).Sum(c => c.TotalAmount);

            return View();
        }

        // GET: HR/ManageUsers
        public async Task<IActionResult> ManageUsers()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var users = await _userService.GetAllUsersAsync();
            return View(users);
        }

        // GET: HR/CreateUser
        public IActionResult CreateUser()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        // POST: HR/CreateUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateUser(User user, string password)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            // Remove validation for fields we don't need
            ModelState.Remove("PasswordHash");
            ModelState.Remove("Claims");

            if (string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("password", "Password is required.");
                return View(user);
            }

            // Validate hourly rate for lecturers
            if (user.Role == UserRoles.Lecturer)
            {
                if (user.HourlyRate == null || user.HourlyRate <= 0)
                {
                    ModelState.AddModelError("HourlyRate", "Hourly rate is required for lecturers and must be greater than 0.");
                    return View(user);
                }
            }
            else
            {
                // Non-lecturers should not have hourly rate
                user.HourlyRate = null;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _userService.CreateUserAsync(user, password);
                    TempData["SuccessMessage"] = $"User {user.FirstName} {user.LastName} created successfully! Login: {user.Email} / {password}";
                    return RedirectToAction(nameof(ManageUsers));
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Error creating user: {ex.Message}");
                }
            }

            // If we got here, something failed, redisplay form
            return View(user);
        }

        // GET: HR/EditUser/5
        public async Task<IActionResult> EditUser(int id)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = await _userService.GetUserByIdAsync(id);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction(nameof(ManageUsers));
            }

            return View(user);
        }

        // POST: HR/EditUser/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditUser(int id, User user, string? newPassword)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            if (id != user.UserId)
            {
                TempData["ErrorMessage"] = "Invalid user ID.";
                return RedirectToAction(nameof(ManageUsers));
            }

            // Validate hourly rate for lecturers
            if (user.Role == UserRoles.Lecturer && (user.HourlyRate == null || user.HourlyRate <= 0))
            {
                ModelState.AddModelError("HourlyRate", "Hourly rate is required for lecturers and must be greater than 0.");
                return View(user);
            }

            // Non-lecturers should not have hourly rate
            if (user.Role != UserRoles.Lecturer)
            {
                user.HourlyRate = null;
            }

            if (ModelState.IsValid)
            {
                try
                {
                    await _userService.UpdateUserAsync(user);

                    // Update password if provided
                    if (!string.IsNullOrWhiteSpace(newPassword))
                    {
                        var existingUser = await _userService.GetUserByIdAsync(id);
                        if (existingUser != null)
                        {
                            existingUser.PasswordHash = newPassword;
                            await _userService.UpdateUserAsync(existingUser);
                        }
                    }

                    TempData["SuccessMessage"] = $"User {user.FirstName} {user.LastName} updated successfully!";
                    return RedirectToAction(nameof(ManageUsers));
                }
                catch (InvalidOperationException ex)
                {
                    ModelState.AddModelError("", ex.Message);
                }
            }

            return View(user);
        }

        // POST: HR/DeleteUser/5
        [HttpPost]
        public async Task<IActionResult> DeleteUser(int id)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            await _userService.DeleteUserAsync(id);
            TempData["SuccessMessage"] = "User deactivated successfully!";
            return RedirectToAction(nameof(ManageUsers));
        }

        // GET: HR/Reports
        public async Task<IActionResult> Reports()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var approvedClaims = (await _claimService.GetAllClaimsAsync())
                .Where(c => c.Status == ClaimStatus.Approved)
                .OrderByDescending(c => c.ApprovedDate)
                .ToList();

            return View(approvedClaims);
        }

        // GET: HR/GenerateInvoice/5
        public async Task<IActionResult> GenerateInvoice(int claimId)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var claim = await _claimService.GetClaimByIdAsync(claimId);
            if (claim == null || claim.Status != ClaimStatus.Approved)
            {
                TempData["ErrorMessage"] = "Claim not found or not approved.";
                return RedirectToAction(nameof(Reports));
            }

            return View(claim);
        }
    }
}