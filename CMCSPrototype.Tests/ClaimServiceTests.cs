using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.EntityFrameworkCore;
using CMCSPrototype.Data;
using CMCSPrototype.Models;
using System.Threading.Tasks;
using System.Linq;
using System;

namespace CMCSPrototype.Tests
{
    [TestClass]
    public class ClaimServiceTests
    {
        private ApplicationDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: System.Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            return context;
        }

        private async Task<User> CreateTestLecturer(ApplicationDbContext context)
        {
            var lecturer = new User
            {
                FirstName = "Test",
                LastName = "Lecturer",
                Email = "lecturer@test.com",
                PasswordHash = "password",
                Role = UserRoles.Lecturer,
                HourlyRate = 250m,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.Users.Add(lecturer);
            await context.SaveChangesAsync();
            return lecturer;
        }

        [TestMethod]
        public async Task AddClaimAsync_ShouldAddClaimToDatabase()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var claimService = new ClaimService(context);
            var lecturer = await CreateTestLecturer(context);

            var claim = new Claim
            {
                LecturerId = lecturer.UserId,
                PeriodStart = DateTime.Now.AddDays(-30),
                PeriodEnd = DateTime.Now,
                HoursWorked = 40,
                HourlyRate = 250m,
                TotalAmount = 10000m
            };

            // Act
            await claimService.AddClaimAsync(claim);
            var claims = await claimService.GetAllClaimsAsync();

            // Assert
            Assert.AreEqual(1, claims.Count);
            Assert.AreEqual(ClaimStatus.PendingVerification, claims[0].Status);
        }

        [TestMethod]
        public async Task GetPendingVerificationClaimsAsync_ShouldReturnOnlyPendingClaims()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var claimService = new ClaimService(context);
            var lecturer = await CreateTestLecturer(context);

            await claimService.AddClaimAsync(new Claim
            {
                LecturerId = lecturer.UserId,
                PeriodStart = DateTime.Now.AddDays(-30),
                PeriodEnd = DateTime.Now,
                HoursWorked = 40,
                HourlyRate = 250m
            });

            var claim2 = new Claim
            {
                LecturerId = lecturer.UserId,
                PeriodStart = DateTime.Now.AddDays(-60),
                PeriodEnd = DateTime.Now.AddDays(-30),
                HoursWorked = 50,
                HourlyRate = 250m
            };
            await claimService.AddClaimAsync(claim2);

            // Verify one claim (moves it to PendingApproval)
            var allClaims = await claimService.GetAllClaimsAsync();
            await claimService.VerifyClaimAsync(allClaims[0].ClaimId, lecturer.UserId);

            // Act
            var pendingClaims = await claimService.GetPendingVerificationClaimsAsync();

            // Assert
            Assert.AreEqual(1, pendingClaims.Count);
            Assert.AreEqual(ClaimStatus.PendingVerification, pendingClaims[0].Status);
        }

        [TestMethod]
        public async Task VerifyClaimAsync_ShouldUpdateClaimStatusToPendingApproval()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var claimService = new ClaimService(context);
            var lecturer = await CreateTestLecturer(context);

            var coordinator = new User
            {
                FirstName = "Test",
                LastName = "Coordinator",
                Email = "coord@test.com",
                PasswordHash = "password",
                Role = UserRoles.Coordinator,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.Users.Add(coordinator);
            await context.SaveChangesAsync();

            var claim = new Claim
            {
                LecturerId = lecturer.UserId,
                PeriodStart = DateTime.Now.AddDays(-30),
                PeriodEnd = DateTime.Now,
                HoursWorked = 40,
                HourlyRate = 250m
            };
            await claimService.AddClaimAsync(claim);
            var claims = await claimService.GetAllClaimsAsync();

            // Act
            await claimService.VerifyClaimAsync(claims[0].ClaimId, coordinator.UserId, "Looks good");
            var verifiedClaim = await claimService.GetClaimByIdAsync(claims[0].ClaimId);

            // Assert
            Assert.AreEqual(ClaimStatus.PendingApproval, verifiedClaim.Status);
            Assert.AreEqual(coordinator.UserId, verifiedClaim.VerifiedByUserId);
            Assert.AreEqual("Looks good", verifiedClaim.CoordinatorComments);
            Assert.IsNotNull(verifiedClaim.VerifiedDate);
        }

        [TestMethod]
        public async Task ApproveClaimAsync_ShouldUpdateClaimStatusToApproved()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var claimService = new ClaimService(context);
            var lecturer = await CreateTestLecturer(context);

            var manager = new User
            {
                FirstName = "Test",
                LastName = "Manager",
                Email = "manager@test.com",
                PasswordHash = "password",
                Role = UserRoles.Manager,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.Users.Add(manager);
            await context.SaveChangesAsync();

            var claim = new Claim
            {
                LecturerId = lecturer.UserId,
                PeriodStart = DateTime.Now.AddDays(-30),
                PeriodEnd = DateTime.Now,
                HoursWorked = 40,
                HourlyRate = 250m,
                Status = ClaimStatus.PendingApproval // Already verified
            };
            await claimService.AddClaimAsync(claim);
            var claims = await claimService.GetAllClaimsAsync();

            // Manually set to PendingApproval since AddClaim sets to PendingVerification
            claims[0].Status = ClaimStatus.PendingApproval;
            await context.SaveChangesAsync();

            // Act
            await claimService.ApproveClaimAsync(claims[0].ClaimId, manager.UserId, "Approved");
            var approvedClaim = await claimService.GetClaimByIdAsync(claims[0].ClaimId);

            // Assert
            Assert.AreEqual(ClaimStatus.Approved, approvedClaim.Status);
            Assert.AreEqual(manager.UserId, approvedClaim.ApprovedByUserId);
            Assert.AreEqual("Approved", approvedClaim.ManagerComments);
            Assert.IsNotNull(approvedClaim.ApprovedDate);
        }

        [TestMethod]
        public async Task RejectClaimAsync_ShouldUpdateClaimStatusToRejected()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var claimService = new ClaimService(context);
            var lecturer = await CreateTestLecturer(context);

            var coordinator = new User
            {
                FirstName = "Test",
                LastName = "Coordinator",
                Email = "coord@test.com",
                PasswordHash = "password",
                Role = UserRoles.Coordinator,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.Users.Add(coordinator);
            await context.SaveChangesAsync();

            var claim = new Claim
            {
                LecturerId = lecturer.UserId,
                PeriodStart = DateTime.Now.AddDays(-30),
                PeriodEnd = DateTime.Now,
                HoursWorked = 40,
                HourlyRate = 250m
            };
            await claimService.AddClaimAsync(claim);
            var claims = await claimService.GetAllClaimsAsync();

            // Act
            await claimService.RejectClaimAsync(claims[0].ClaimId, coordinator.UserId, "Invalid hours");
            var rejectedClaim = await claimService.GetClaimByIdAsync(claims[0].ClaimId);

            // Assert
            Assert.AreEqual(ClaimStatus.Rejected, rejectedClaim.Status);
            Assert.AreEqual("Invalid hours", rejectedClaim.CoordinatorComments);
        }

        [TestMethod]
        public async Task GetClaimsByLecturerAsync_ShouldReturnOnlyLecturerClaims()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var claimService = new ClaimService(context);
            var lecturer1 = await CreateTestLecturer(context);

            var lecturer2 = new User
            {
                FirstName = "Another",
                LastName = "Lecturer",
                Email = "lecturer2@test.com",
                PasswordHash = "password",
                Role = UserRoles.Lecturer,
                HourlyRate = 300m,
                IsActive = true,
                CreatedDate = DateTime.Now
            };
            context.Users.Add(lecturer2);
            await context.SaveChangesAsync();

            await claimService.AddClaimAsync(new Claim
            {
                LecturerId = lecturer1.UserId,
                PeriodStart = DateTime.Now.AddDays(-30),
                PeriodEnd = DateTime.Now,
                HoursWorked = 40,
                HourlyRate = 250m
            });

            await claimService.AddClaimAsync(new Claim
            {
                LecturerId = lecturer2.UserId,
                PeriodStart = DateTime.Now.AddDays(-30),
                PeriodEnd = DateTime.Now,
                HoursWorked = 50,
                HourlyRate = 300m
            });

            await claimService.AddClaimAsync(new Claim
            {
                LecturerId = lecturer1.UserId,
                PeriodStart = DateTime.Now.AddDays(-60),
                PeriodEnd = DateTime.Now.AddDays(-30),
                HoursWorked = 35,
                HourlyRate = 250m
            });

            // Act
            var lecturer1Claims = await claimService.GetClaimsByLecturerAsync(lecturer1.UserId);

            // Assert
            Assert.AreEqual(2, lecturer1Claims.Count);
            Assert.IsTrue(lecturer1Claims.All(c => c.LecturerId == lecturer1.UserId));
        }
    }
}