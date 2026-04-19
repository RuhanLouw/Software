using ASA110_Test_Jig.Services;
using EFDataAccessLibrary.DataAccess;
using EFDataAccessLibrary.Enums;
using EFDataAccessLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MSTests.DBSeeding
{
    [TestClass]
    public class Userseeding
    {
        private TestJigContext _context = null!;

        [TestInitialize]
        public void Initialize()
        {
            _context = new TestJigContext("Data Source=D:\\TestJig2.0\\Data\\Database\\TestJig.db");
        }

        [TestMethod]
        [Obsolete("This method is deprecated. Use SeedUserWithUserService instead.")]
        public void SeedUser()
        {
            var user = new User();
            user.UserId = Guid.Parse("DA4AB9C0-3B27-42A0-8314-10D1B333F036");
            user.UserName = "Marco";
            user.Password = "password";
            user.UserTypes = UserTypes.TestUser;

            _context.Users.Add(user);
            _context.SaveChanges();
        }

        [TestMethod]
        public void SeedUserWithUserService()
        {
            UserService.CreateNewUser("Marco","password",UserTypes.TestUser);
        }

        [TestMethod]
        public void SeedAdminWithUserService()
        {
            UserService.CreateNewUser("Admin", "temppwd375", UserTypes.Admin);
        }

        [TestMethod]
        public void DeleteUser()
        {
            UserService.DeleteUser(Guid.Parse("DA4AB9C0-3B27-42A0-8314-10D1B333F036"));
        }

        [TestMethod]
        public void LogUserIn()
        {
            Console.WriteLine("User type: " + UserService.LogUserIn("Marco", "password").ToString());
        }
    }
}
