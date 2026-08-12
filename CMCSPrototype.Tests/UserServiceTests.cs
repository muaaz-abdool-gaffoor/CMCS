using Microsoft.VisualStudio.TestTools.UnitTesting;
using Microsoft.EntityFrameworkCore;
using CMCSPrototype.Data;
using CMCSPrototype.Models;
using System.Threading.Tasks;
using System.Linq;

namespace CMCSPrototype.Tests
{
    [TestClass]
    public class UserServiceTests
    {
        private ApplicationDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: System.Guid.NewGuid().ToString())
                .Options;

            var context = new ApplicationDbContext(options);
            return context;
        }

        [TestMethod]
        public async Task CreateUser_ShouldAddUserToDatabase()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var userService = new UserService(context);
            var user = new User
            {
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@test.com",
                Role = UserRoles.Lecturer,
                HourlyRate = 250.00m
            };

            // Act
            var result = await userService.CreateUserAsync(user, "password123");

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("John", result.FirstName);
            Assert.AreEqual("john.doe@test.com", result.Email);
            Assert.AreEqual(1, context.Users.Count());
        }

        [TestMethod]
        public async Task AuthenticateAsync_WithValidCredentials_ShouldReturnUser()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var userService = new UserService(context);
            await userService.CreateUserAsync(new User
            {
                FirstName = "Jane",
                LastName = "Smith",
                Email = "jane@test.com",
                Role = UserRoles.Lecturer,
                HourlyRate = 300.00m
            }, "password123");

            // Act
            var result = await userService.AuthenticateAsync("jane@test.com", "password123");

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("Jane", result.FirstName);
            Assert.AreEqual("jane@test.com", result.Email);
        }

        [TestMethod]
        public async Task AuthenticateAsync_WithInvalidCredentials_ShouldReturnNull()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var userService = new UserService(context);
            await userService.CreateUserAsync(new User
            {
                FirstName = "Jane",
                LastName = "Smith",
                Email = "jane@test.com",
                Role = UserRoles.Lecturer,
                HourlyRate = 300.00m
            }, "password123");

            // Act
            var result = await userService.AuthenticateAsync("jane@test.com", "wrongpassword");

            // Assert
            Assert.IsNull(result);
        }

        [TestMethod]
        public async Task GetAllLecturersAsync_ShouldReturnOnlyLecturers()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var userService = new UserService(context);

            await userService.CreateUserAsync(new User
            {
                FirstName = "Lecturer1",
                LastName = "Test",
                Email = "lec1@test.com",
                Role = UserRoles.Lecturer,
                HourlyRate = 250m
            }, "pass");

            await userService.CreateUserAsync(new User
            {
                FirstName = "Coordinator1",
                LastName = "Test",
                Email = "coord@test.com",
                Role = UserRoles.Coordinator
            }, "pass");

            await userService.CreateUserAsync(new User
            {
                FirstName = "Lecturer2",
                LastName = "Test",
                Email = "lec2@test.com",
                Role = UserRoles.Lecturer,
                HourlyRate = 300m
            }, "pass");

            // Act
            var lecturers = await userService.GetAllLecturersAsync();

            // Assert
            Assert.AreEqual(2, lecturers.Count);
            Assert.IsTrue(lecturers.All(u => u.Role == UserRoles.Lecturer));
        }

        [TestMethod]
        public async Task UpdateUserAsync_ShouldUpdateUserDetails()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var userService = new UserService(context);
            var user = await userService.CreateUserAsync(new User
            {
                FirstName = "Original",
                LastName = "Name",
                Email = "original@test.com",
                Role = UserRoles.Lecturer,
                HourlyRate = 200m
            }, "pass");

            // Act
            user.FirstName = "Updated";
            user.HourlyRate = 350m;
            var updated = await userService.UpdateUserAsync(user);

            // Assert
            Assert.AreEqual("Updated", updated.FirstName);
            Assert.AreEqual(350m, updated.HourlyRate);
        }

        [TestMethod]
        public async Task DeleteUserAsync_ShouldDeactivateUser()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var userService = new UserService(context);
            var user = await userService.CreateUserAsync(new User
            {
                FirstName = "ToDelete",
                LastName = "User",
                Email = "delete@test.com",
                Role = UserRoles.Lecturer,
                HourlyRate = 250m
            }, "pass");

            // Act
            await userService.DeleteUserAsync(user.UserId);
            var deletedUser = await userService.GetUserByIdAsync(user.UserId);

            // Assert
            Assert.IsNotNull(deletedUser);
            Assert.IsFalse(deletedUser.IsActive);
        }
    }
}