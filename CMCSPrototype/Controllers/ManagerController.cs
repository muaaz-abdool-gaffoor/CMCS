using Microsoft.AspNetCore.Mvc;
using CMCSPrototype.Data;
using CMCSPrototype.Models;
using CMCSPrototype.Helpers;

namespace CMCSPrototype.Controllers
{
    public class ManagerController : Controller
    {
        private readonly IClaimService _claimService;

        public ManagerController(IClaimService claimService)
        {
            _claimService = claimService;
        }

      
        // Check if user is logged in and is a Manager or HR
        private bool CheckAccess()
        {
            if (!SessionHelper.IsLoggedIn(HttpContext.Session))
            {
                return false;
            }

            var role = SessionHelper.GetUserRole(HttpContext.Session);
            return role == UserRoles.Manager || role == UserRoles.HR; // Allow both Manager and HR
        }

        // GET: Manager/AllClaims
        public async Task<IActionResult> AllClaims()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var allClaims = await _claimService.GetAllClaimsAsync();
            return View(allClaims);
        }

        // GET: Manager/PendingApproval
        public async Task<IActionResult> PendingApproval()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var pendingApprovalClaims = await _claimService.GetPendingApprovalClaimsAsync();
            return View(pendingApprovalClaims);
        }

        // POST: Manager/ApproveClaim
        [HttpPost]
        public async Task<IActionResult> ApproveClaim(int claimId, string? managerComments)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            if (claimId <= 0)
            {
                TempData["ErrorMessage"] = "Invalid claim ID.";
                return RedirectToAction(nameof(PendingApproval));
            }

            var claim = await _claimService.GetClaimByIdAsync(claimId);
            if (claim == null)
            {
                TempData["ErrorMessage"] = "Claim not found.";
                return RedirectToAction(nameof(PendingApproval));
            }

            if (claim.Status != ClaimStatus.PendingApproval)
            {
                TempData["ErrorMessage"] = "Only verified claims pending approval can be approved.";
                return RedirectToAction(nameof(PendingApproval));
            }

            // Get manager ID from session
            var managerId = SessionHelper.GetUserId(HttpContext.Session);
            await _claimService.ApproveClaimAsync(claimId, managerId!.Value, managerComments);

            TempData["SuccessMessage"] = $"Claim {claimId} has been approved successfully!";
            return RedirectToAction(nameof(PendingApproval));
        }

        // POST: Manager/RejectClaim
        [HttpPost]
        public async Task<IActionResult> RejectClaim(int claimId, string? managerComments)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            if (claimId <= 0)
            {
                TempData["ErrorMessage"] = "Invalid claim ID.";
                return RedirectToAction(nameof(PendingApproval));
            }

            var claim = await _claimService.GetClaimByIdAsync(claimId);
            if (claim == null)
            {
                TempData["ErrorMessage"] = "Claim not found.";
                return RedirectToAction(nameof(PendingApproval));
            }

            if (claim.Status != ClaimStatus.PendingApproval)
            {
                TempData["ErrorMessage"] = "Only verified claims pending approval can be rejected.";
                return RedirectToAction(nameof(PendingApproval));
            }

            // Get manager ID from session
            var managerId = SessionHelper.GetUserId(HttpContext.Session);
            await _claimService.RejectClaimAsync(claimId, managerId!.Value, managerComments);

            TempData["SuccessMessage"] = $"Claim {claimId} has been rejected.";
            return RedirectToAction(nameof(PendingApproval));
        }
    }
}