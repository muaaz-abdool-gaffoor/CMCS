using Microsoft.AspNetCore.Mvc;
using CMCSPrototype.Models;
using CMCSPrototype.Data;
using CMCSPrototype.Helpers;

namespace CMCSPrototype.Controllers
{
    public class CoordinatorController : Controller
    {
        private readonly IClaimService _claimService;

        public CoordinatorController(IClaimService claimService)
        {
            _claimService = claimService;
        }

        // Check if user is logged in and is a Coordinator
        private bool CheckAccess()
        {
            if (!SessionHelper.IsLoggedIn(HttpContext.Session))
            {
                return false;
            }

            var role = SessionHelper.GetUserRole(HttpContext.Session);
            return role == UserRoles.Coordinator;
        }

        // GET: Coordinator/PendingClaims
        public async Task<IActionResult> PendingClaims()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var pendingClaims = await _claimService.GetPendingVerificationClaimsAsync();
            return View(pendingClaims);
        }

        // POST: Coordinator/VerifyClaim
        [HttpPost]
        public async Task<IActionResult> VerifyClaim(int claimId, string? coordinatorComments)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            if (claimId <= 0)
            {
                TempData["ErrorMessage"] = "Invalid claim ID.";
                return RedirectToAction(nameof(PendingClaims));
            }

            var claim = await _claimService.GetClaimByIdAsync(claimId);
            if (claim == null)
            {
                TempData["ErrorMessage"] = "Claim not found.";
                return RedirectToAction(nameof(PendingClaims));
            }

            if (claim.Status != ClaimStatus.PendingVerification)
            {
                TempData["ErrorMessage"] = "Only pending verification claims can be verified.";
                return RedirectToAction(nameof(PendingClaims));
            }

            // Get coordinator ID from session
            var coordinatorId = SessionHelper.GetUserId(HttpContext.Session);
            await _claimService.VerifyClaimAsync(claimId, coordinatorId!.Value, coordinatorComments);

            TempData["SuccessMessage"] = $"Claim {claimId} has been verified and sent to Academic Manager for approval!";
            return RedirectToAction(nameof(PendingClaims));
        }

        // POST: Coordinator/RejectClaim
        [HttpPost]
        public async Task<IActionResult> RejectClaim(int claimId, string? coordinatorComments)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            if (claimId <= 0)
            {
                TempData["ErrorMessage"] = "Invalid claim ID.";
                return RedirectToAction(nameof(PendingClaims));
            }

            var claim = await _claimService.GetClaimByIdAsync(claimId);
            if (claim == null)
            {
                TempData["ErrorMessage"] = "Claim not found.";
                return RedirectToAction(nameof(PendingClaims));
            }

            if (claim.Status != ClaimStatus.PendingVerification)
            {
                TempData["ErrorMessage"] = "Only pending verification claims can be rejected.";
                return RedirectToAction(nameof(PendingClaims));
            }

            // Get coordinator ID from session
            var coordinatorId = SessionHelper.GetUserId(HttpContext.Session);
            await _claimService.RejectClaimAsync(claimId, coordinatorId!.Value, coordinatorComments);

            TempData["SuccessMessage"] = $"Claim {claimId} has been rejected.";
            return RedirectToAction(nameof(PendingClaims));
        }
    }
}