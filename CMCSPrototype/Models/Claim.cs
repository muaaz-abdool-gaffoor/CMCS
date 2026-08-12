using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CMCSPrototype.Models
{
    public class Claim
    {
        [Key]
        public int ClaimId { get; set; }

        // Foreign key to User
        [Required]
        public int LecturerId { get; set; }

        [ForeignKey("LecturerId")]
        public virtual User? Lecturer { get; set; }

        [Required]
        [Display(Name = "Period Start Date")]
        public DateTime PeriodStart { get; set; }

        [Required]
        [Display(Name = "Period End Date")]
        public DateTime PeriodEnd { get; set; }

        [Required]
        [Range(0.5, 200, ErrorMessage = "Hours worked must be between 0.5 and 200")]
        [Display(Name = "Hours Worked")]
        public decimal HoursWorked { get; set; }

        [Required]
        [Range(1, 10000, ErrorMessage = "Hourly rate must be between 1 and 10000")]
        [Display(Name = "Hourly Rate")]
        public decimal HourlyRate { get; set; }

        [Display(Name = "Total Amount")]
        public decimal TotalAmount { get; set; }

        [Display(Name = "Additional Notes")]
        [StringLength(1000)]
        public string? AdditionalNotes { get; set; }

        [Display(Name = "Supporting Document")]
        [StringLength(500)]
        public string? SupportingDocumentPath { get; set; }

        [StringLength(255)]
        public string? SupportingDocumentName { get; set; }

        public ClaimStatus Status { get; set; } = ClaimStatus.PendingVerification;

        [Display(Name = "Submitted Date")]
        public DateTime SubmittedDate { get; set; }

        // Coordinator who verified the claim
        public int? VerifiedByUserId { get; set; }

        [ForeignKey("VerifiedByUserId")]
        public virtual User? VerifiedByUser { get; set; }

        public DateTime? VerifiedDate { get; set; }

        // Manager who approved/rejected the claim
        public int? ApprovedByUserId { get; set; }

        [ForeignKey("ApprovedByUserId")]
        public virtual User? ApprovedByUser { get; set; }

        public DateTime? ApprovedDate { get; set; }

        [StringLength(500)]
        public string? CoordinatorComments { get; set; }

        [StringLength(500)]
        public string? ManagerComments { get; set; }
    }

    public enum ClaimStatus
    {
        PendingVerification,  // Submitted, waiting for coordinator verification
        PendingApproval,      // Verified by coordinator, waiting for manager approval
        Approved,             // Approved by manager (final)
        Rejected              // Rejected by coordinator or manager
    }
}