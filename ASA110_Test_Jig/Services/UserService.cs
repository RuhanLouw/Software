
using Core.Repositories;
using EFDataAccessLibrary.Enums;
using EFDataAccessLibrary.Models;
using Microsoft.AspNetCore.Identity;
using Serilog;

namespace ASA110_Test_Jig.Services
{
    public class UserService
    {
        private readonly TestJigRepository _repo;
        private readonly PasswordHasher<User> _passwordHasher = new();

        // Old behavior retained for traceability:
        // these fields were static, which made the signed-in operator process-global instead of scoped to the active service instance.
        // private static User UserCTX = null!;
        // private static bool signInStatus = false;

        private User _userContext = new User
        {
            UserId = Guid.Empty,
            UserName = string.Empty,
            Password = string.Empty
        };
        private bool _signInStatus = false;

        public UserService(TestJigRepository repo)
        {
            _repo = repo;

            // Old behavior retained for traceability:
            // each service construction reset the process-global user context.
            // UserCTX = new User { UserId = Guid.Empty };
        }

        public async Task<UserTypes> LogUserIn(string username, string password)
        {
            try
            {
                var ctx = await _repo.GetUserByUsername(username);
                if (ctx == null)
                {
                    _signInStatus = false;
                    return UserTypes.Unkown;
                }

                // Use PasswordHasher instead of Crypto
                var result = _passwordHasher.VerifyHashedPassword(ctx, ctx.Password, password);
                if (result == PasswordVerificationResult.Failed)
                {
                    _signInStatus = false;
                    return UserTypes.Unkown;
                }

                _userContext = ctx;
                _signInStatus = true;
                return ctx.UserTypes;
            }
            catch (InvalidOperationException)
            {
                Log.Information("Invalid login attempt");
                _signInStatus = false;
                return UserTypes.Unkown;
            }
        }

        public async Task<bool> CreateNewUser(string username, string password, UserTypes usertype = UserTypes.Unkown)
        {
            if (await _repo.GetUserByUsername(username) != null)
                return false;

            var user = new User
            {
                UserId = Guid.NewGuid(),
                UserName = username,
                Password = _passwordHasher.HashPassword(null!, password),
                UserTypes = usertype
            };

            await _repo.CreateUser(user);
            return true;
        }

        public async Task DeleteUser(Guid id) => await _repo.DeleteUser(id);
        public async Task<List<User>> GetAllUsers() => await _repo.GetAllUsers();

        // Old behavior retained for traceability:
        // public static string GetUsername() => UserCTX.UserName;
        // public static Guid GetID() => UserCTX.UserId;
        // public static bool GetSignInStatus() => signInStatus;
        // public static void signUserOut()
        // {
        //     signInStatus = false;
        // }

        public string GetUsername() => _userContext.UserName;
        public Guid GetID() => _userContext.UserId;
        public bool GetSignInStatus() => _signInStatus;
        public void SignUserOut()
        {
            _signInStatus = false;
            _userContext = new User
            {
                UserId = Guid.Empty,
                UserName = string.Empty,
                Password = string.Empty
            };
        }

    }
}


//using Core.Repositories;
//using EFDataAccessLibrary.Enums;
//using EFDataAccessLibrary.Models;
//using Serilog;
//using System.Web.Helpers;

//namespace ASA110_Test_Jig.Services
//{
//    public class UserService
//    {
//        private readonly TestJigRepository _repo;

//        public UserService(TestJigRepository repo)
//        {
//            _repo = repo;
//            UserCTX = new User();
//            UserCTX.UserId = Guid.Empty;
//        }

//        private static User UserCTX = null!;
//        private static bool signInStatus = false;

//        public async Task<UserTypes> LogUserIn(string Username, string Password)
//        {
//            try
//            {
//                var ctx = await _repo.GetUserByUsername(Username);

//                if (ctx == null)
//                {
//                    return UserTypes.Unkown;
//                }

//                if (!Crypto.VerifyHashedPassword(ctx.Password, Password))
//                {
//                    return UserTypes.Unkown;
//                }
//                UserCTX = ctx;
//                signInStatus = true;
//                return ctx.UserTypes;
//            }
//            catch (InvalidOperationException)
//            {
//                Log.Information("Invalid login attempt");
//                return UserTypes.Unkown;
//            }
//        }

//        public async Task<bool> CreateNewUser(string Username, string Password, UserTypes usertype = UserTypes.Unkown)
//        {
//            var useralreadyexists = await _repo.GetUserByUsername(Username);
//            if (useralreadyexists != null)
//            {
//                return false;
//            }

//            var user = new User();
//            user.UserId = Guid.NewGuid();
//            user.UserName = Username;
//            user.Password = Crypto.HashPassword(Password);
//            user.UserTypes = usertype;
//            await _repo.CreateUser(user);
//            return true;
//        }

//        public async Task DeleteUser(Guid ID)
//        {
//            await _repo.DeleteUser(ID);
//        }

//        public async Task<List<User>> GetAllUsers()
//        {
//            return await _repo.GetAllUsers();
//        }

//        public static string GetUsername()
//        {
//            return UserCTX.UserName;
//        }

//        public static Guid GetID()
//        {
//            return UserCTX.UserId;
//        }

//        public static bool GetSignInStatus()
//        {
//            return signInStatus;
//        }

//        public static void signUserOut()
//        {
//            signInStatus = false;
//        }
//    }
//}



//using Core.Repositories;
//using EFDataAccessLibrary.Enums;
//using EFDataAccessLibrary.Models;
//using Microsoft.AspNetCore.Identity;
//using Serilog;

//namespace ASA110_Test_Jig.Services
//{
//    public class UserService
//    {
//        private readonly TestJigRepository _repo;
//        private readonly PasswordHasher<User> _passwordHasher = new();

//        private static User UserCTX = null!;
//        private static bool signInStatus = false;

//        public UserService(TestJigRepository repo)
//        {
//            _repo = repo;
//            UserCTX = new User { UserId = Guid.Empty };
//        }

//        public async Task<UserTypes> LogUserIn(string username, string password)
//        {
//            try
//            {
//                var ctx = await _repo.GetUserByUsername(username);
//                if (ctx == null)
//                    return UserTypes.Unkown;

//                // Use PasswordHasher instead of Crypto
//                var result = _passwordHasher.VerifyHashedPassword(ctx, ctx.Password, password);
//                if (result == PasswordVerificationResult.Failed)
//                    return UserTypes.Unkown;

//                UserCTX = ctx;
//                signInStatus = true;
//                return ctx.UserTypes;
//            }
//            catch (InvalidOperationException)
//            {
//                Log.Information("Invalid login attempt");
//                return UserTypes.Unkown;
//            }
//        }

//        public async Task<bool> CreateNewUser(string username, string password, UserTypes usertype = UserTypes.Unkown)
//        {
//            if (await _repo.GetUserByUsername(username) != null)
//                return false;

//            var user = new User
//            {
//                UserId = Guid.NewGuid(),
//                UserName = username,
//                Password = _passwordHasher.HashPassword(null!, password),
//                UserTypes = usertype
//            };

//            await _repo.CreateUser(user);
//            return true;
//        }

//        public async Task DeleteUser(Guid id) => await _repo.DeleteUser(id);
//        public async Task<List<User>> GetAllUsers() => await _repo.GetAllUsers();

//        public static string GetUsername() => UserCTX.UserName;
//        public static Guid GetID() => UserCTX.UserId;
//        public static bool GetSignInStatus() => signInStatus;
//         public static void signUserOut()
//        {
//            signInStatus = false;
//        }

//    }
//}




//using Core.Repositories;
//using EFDataAccessLibrary.Enums;
//using EFDataAccessLibrary.Models;
//using Microsoft.AspNetCore.Identity;
//using Microsoft.AspNetCore.Mvc.ViewFeatures;
//using Serilog;
//using System.Security.Cryptography;

//namespace ASA110_Test_Jig.Services
//{
//    public class UserService
//    {
//        private readonly TestJigRepository _repo;

//        private readonly PasswordHasher<User> _passwordHasher = new();

//        private static User UserCTX = null!;
//        private static bool signInStatus = false;

//        public UserService(TestJigRepository repo)
//        {
//            _repo = repo;
//            UserCTX = new User { UserId = Guid.Empty };


//            //_repo = repo;
//            //UserCTX = new User();
//            //UserCTX.UserId = Guid.Empty;
//        }

//        //private static User UserCTX = null!;
//        //private static bool signInStatus = false;

//        public async Task<UserTypes> LogUserIn(string Username, string Password)
//        {
//            try
//            {
//                var ctx = await _repo.GetUserByUsername(Username);

//                if (ctx == null)
//                {
//                    return UserTypes.Unkown;
//                }

//                if (!Crypto.VerifyHashedPassword(ctx.Password, Password))
//                {
//                    return UserTypes.Unkown;
//                }
//                UserCTX = ctx;
//                signInStatus = true;
//                return ctx.UserTypes;
//            }
//            catch (InvalidOperationException)
//            {
//                Log.Information("Invalid login attempt");
//                return UserTypes.Unkown;
//            }
//        }

//        public async Task<bool> CreateNewUser(string Username, string Password, UserTypes usertype = UserTypes.Unkown)
//        {
//            var useralreadyexists = await _repo.GetUserByUsername(Username);
//            if (useralreadyexists != null)
//            {
//                return false;
//            }

//            var user = new User();
//            user.UserId = Guid.NewGuid();
//            user.UserName = Username;
//            user.Password = Crypto.HashPassword(Password);
//            user.UserTypes = usertype;
//            await _repo.CreateUser(user);
//            return true;
//        }

//        public async Task DeleteUser(Guid ID)
//        {
//            await _repo.DeleteUser(ID);
//        }

//        public async Task<List<User>> GetAllUsers()
//        {
//            return await _repo.GetAllUsers();
//        }

//        public static string GetUsername()
//        {
//            return UserCTX.UserName;
//        }

//        public static Guid GetID()
//        {
//            return UserCTX.UserId;
//        }

//        public static bool GetSignInStatus()
//        {
//            return signInStatus;
//        }

//        public static void signUserOut()
//        {
//            signInStatus = false;
//        }
//    }
//}
