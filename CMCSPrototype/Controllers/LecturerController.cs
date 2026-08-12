using Microsoft.AspNetCore.Mvc;
using CMCSPrototype.Models;
using CMCSPrototype.Data;
using CMCSPrototype.Services;
using CMCSPrototype.Helpers;

namespace CMCSPrototype.Controllers
{
    public class LecturerController : Controller
    {
        private readonly IClaimService _claimService;
        private readonly IWebHostEnvironment _environment;
        private readonly IEncryptionService _encryptionService;
        private readonly IUserService _userService; 

        public LecturerController(
            IClaimService claimService,
            IWebHostEnvironment environment,
            IEncryptionService encryptionService,
            IUserService userService) 
        {
            _claimService = claimService;
            _environment = environment;
            _encryptionService = encryptionService;
            _userService = userService; 
        }

        // Check if user is logged in and is a Lecturer
        private bool CheckAccess()
        {
            if (!SessionHelper.IsLoggedIn(HttpContext.Session))
            {
                return false;
            }

            var role = SessionHelper.GetUserRole(HttpContext.Session);
            return role == UserRoles.Lecturer;
        }

        // GET: Lecturer/SubmitClaim
        public IActionResult SubmitClaim()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        // POST: Lecturer/SubmitClaim
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitClaim(Claim claim, IFormFile? supportingDocument)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            // Remove LecturerId from ModelState validation
            ModelState.Remove("LecturerId");
            ModelState.Remove("Lecturer");
            ModelState.Remove("HourlyRate");

            if (ModelState.IsValid)
            {
                // Validate dates
                if (claim.PeriodEnd < claim.PeriodStart)
                {
                    ModelState.AddModelError("PeriodEnd", "Period End Date cannot be before Period Start Date.");
                    return View(claim);
                }

                // Handle file upload with encryption
                if (supportingDocument != null && supportingDocument.Length > 0)
                {
                    // Validate file size (5MB max)
                    if (supportingDocument.Length > 5 * 1024 * 1024)
                    {
                        ModelState.AddModelError("SupportingDocument", "File size cannot exceed 5MB.");
                        return View(claim);
                    }

                    // Validate file type
                    var allowedExtensions = new[] { ".pdf", ".docx", ".xlsx", ".jpg", ".png" };
                    var extension = Path.GetExtension(supportingDocument.FileName).ToLowerInvariant();
                    if (!allowedExtensions.Contains(extension))
                    {
                        ModelState.AddModelError("SupportingDocument", "Invalid file type. Allowed: PDF, DOCX, XLSX, JPG, PNG.");
                        return View(claim);
                    }

                    try
                    {
                        // Read file into byte array
                        byte[] fileData;
                        using (var memoryStream = new MemoryStream())
                        {
                            await supportingDocument.CopyToAsync(memoryStream);
                            fileData = memoryStream.ToArray();
                        }

                        // Encrypt the file data
                        byte[] encryptedData = _encryptionService.EncryptFile(fileData);

                       
                        // Save encrypted file outside wwwroot for security
                        var uploadsFolder = Path.Combine(_environment.ContentRootPath, "App_Data", "uploads");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }

                        var uniqueFileName = $"{Guid.NewGuid()}_{supportingDocument.FileName}.encrypted";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        await System.IO.File.WriteAllBytesAsync(filePath, encryptedData);

                        claim.SupportingDocumentPath = filePath;
                        claim.SupportingDocumentName = supportingDocument.FileName;
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("SupportingDocument", $"Error uploading file: {ex.Message}");
                        return View(claim);
                    }
                }

                // Get lecturer ID from session
                var lecturerId = SessionHelper.GetUserId(HttpContext.Session);
                claim.LecturerId = lecturerId!.Value;

                // Get lecturer's hourly rate from database
                var lecturer = await _userService.GetUserByIdAsync(lecturerId.Value);
                if (lecturer == null || !lecturer.HourlyRate.HasValue)
                {
                    ModelState.AddModelError("", "Your hourly rate has not been set. Please contact HR.");
                    return View(claim);
                }

                // Use the hourly rate from the lecturer's profile
                claim.HourlyRate = lecturer.HourlyRate.Value;

                // Calculate total amount
                claim.TotalAmount = claim.HoursWorked * claim.HourlyRate;

                await _claimService.AddClaimAsync(claim);

                TempData["SuccessMessage"] = "Claim submitted successfully!";
                return RedirectToAction(nameof(ClaimHistory));
            }

            return View(claim);
        }

        // GET: Lecturer/ClaimHistory
        public async Task<IActionResult> ClaimHistory()
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            // Get claims only for the logged-in lecturer
            var lecturerId = SessionHelper.GetUserId(HttpContext.Session);
            var claims = await _claimService.GetClaimsByLecturerAsync(lecturerId!.Value);
            return View(claims);
        }

        // GET: Lecturer/DownloadDocument
        public async Task<IActionResult> DownloadDocument(int claimId)
        {
            if (!CheckAccess())
            {
                return RedirectToAction("Login", "Account");
            }

            var claim = await _claimService.GetClaimByIdAsync(claimId);

            if (claim == null || string.IsNullOrEmpty(claim.SupportingDocumentPath))
            {
                TempData["ErrorMessage"] = "Document not found.";
                return RedirectToAction(nameof(ClaimHistory));
            }

            if (!System.IO.File.Exists(claim.SupportingDocumentPath))
            {
                TempData["ErrorMessage"] = "File does not exist on server.";
                return RedirectToAction(nameof(ClaimHistory));
            }

            try
            {
                // Read encrypted file
                var encryptedData = await System.IO.File.ReadAllBytesAsync(claim.SupportingDocumentPath);

                // Decrypt the file
                var decryptedData = _encryptionService.DecryptFile(encryptedData);

                var fileName = claim.SupportingDocumentName ?? "document";

                return File(decryptedData, "application/octet-stream", fileName);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Error downloading document: {ex.Message}";
                return RedirectToAction(nameof(ClaimHistory));
            }
        }
    }
}