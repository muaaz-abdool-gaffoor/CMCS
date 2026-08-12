using CMCSPrototype.Models;
using Microsoft.EntityFrameworkCore;

namespace CMCSPrototype.Data
{
    public interface IClaimService
    {
        Task<List<Claim>> GetAllClaimsAsync();
        Task<List<Claim>> GetClaimsByLecturerAsync(int lecturerId);
        Task<List<Claim>> GetPendingVerificationClaimsAsync();
        Task<List<Claim>> GetPendingApprovalClaimsAsync();
        Task<Claim?> GetClaimByIdAsync(int claimId);
        Task AddClaimAsync(Claim claim);
        Task VerifyClaimAsync(int claimId, int verifiedByUserId, string? comments = null);
        Task ApproveClaimAsync(int claimId, int approvedByUserId, string? comments = null);
        Task RejectClaimAsync(int claimId, int rejectedByUserId, string? comments = null);
    }

    public class ClaimService : IClaimService
    {
        private readonly ApplicationDbContext _context;

        public ClaimService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Claim>> GetAllClaimsAsync()
        {
            return await _context.Claims
                .Include(c => c.Lecturer)
                .Include(c => c.VerifiedByUser)
                .Include(c => c.ApprovedByUser)
                .OrderByDescending(c => c.SubmittedDate)
                .ToListAsync();
        }

        public async Task<List<Claim>> GetClaimsByLecturerAsync(int lecturerId)
        {
            return await _context.Claims
                .Include(c => c.Lecturer)
                .Include(c => c.VerifiedByUser)
                .Include(c => c.ApprovedByUser)
                .Where(c => c.LecturerId == lecturerId)
                .OrderByDescending(c => c.SubmittedDate)
                .ToListAsync();
        }

        public async Task<List<Claim>> GetPendingVerificationClaimsAsync()
        {
            return await _context.Claims
                .Include(c => c.Lecturer)
                .Where(c => c.Status == ClaimStatus.PendingVerification)
                .OrderByDescending(c => c.SubmittedDate)
                .ToListAsync();
        }

        public async Task<List<Claim>> GetPendingApprovalClaimsAsync()
        {
            return await _context.Claims
                .Include(c => c.Lecturer)
                .Include(c => c.VerifiedByUser)
                .Where(c => c.Status == ClaimStatus.PendingApproval)
                .OrderByDescending(c => c.SubmittedDate)
                .ToListAsync();
        }

        public async Task<Claim?> GetClaimByIdAsync(int claimId)
        {
            return await _context.Claims
                .Include(c => c.Lecturer)
                .Include(c => c.VerifiedByUser)
                .Include(c => c.ApprovedByUser)
                .FirstOrDefaultAsync(c => c.ClaimId == claimId);
        }

        public async Task AddClaimAsync(Claim claim)
        {
            claim.SubmittedDate = DateTime.Now;
            claim.Status = ClaimStatus.PendingVerification;
            claim.TotalAmount = claim.HoursWorked * claim.HourlyRate;

            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();
        }

        public async Task VerifyClaimAsync(int claimId, int verifiedByUserId, string? comments = null)
        {
            var claim = await GetClaimByIdAsync(claimId);
            if (claim != null && claim.Status == ClaimStatus.PendingVerification)
            {
                claim.Status = ClaimStatus.PendingApproval;
                claim.VerifiedByUserId = verifiedByUserId;
                claim.VerifiedDate = DateTime.Now;
                if (!string.IsNullOrWhiteSpace(comments))
                {
                    claim.CoordinatorComments = comments;
                }

                await _context.SaveChangesAsync();
            }
        }

        public async Task ApproveClaimAsync(int claimId, int approvedByUserId, string? comments = null)
        {
            var claim = await GetClaimByIdAsync(claimId);
            if (claim != null && claim.Status == ClaimStatus.PendingApproval)
            {
                claim.Status = ClaimStatus.Approved;
                claim.ApprovedByUserId = approvedByUserId;
                claim.ApprovedDate = DateTime.Now;
                if (!string.IsNullOrWhiteSpace(comments))
                {
                    claim.ManagerComments = comments;
                }

                await _context.SaveChangesAsync();
            }
        }

        public async Task RejectClaimAsync(int claimId, int rejectedByUserId, string? comments = null)
        {
            var claim = await GetClaimByIdAsync(claimId);
            if (claim != null)
            {
                claim.Status = ClaimStatus.Rejected;

                // Determine if rejected by coordinator or manager
                if (claim.VerifiedByUserId == null)
                {
                    // Rejected by coordinator
                    claim.VerifiedByUserId = rejectedByUserId;
                    claim.VerifiedDate = DateTime.Now;
                    if (!string.IsNullOrWhiteSpace(comments))
                    {
                        claim.CoordinatorComments = comments;
                    }
                }
                else
                {
                    // Rejected by manager
                    claim.ApprovedByUserId = rejectedByUserId;
                    claim.ApprovedDate = DateTime.Now;
                    if (!string.IsNullOrWhiteSpace(comments))
                    {
                        claim.ManagerComments = comments;
                    }
                }

                await _context.SaveChangesAsync();
            }
        }
    }
}