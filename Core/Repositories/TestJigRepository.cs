using Core.Classes;
using Core.ConfigurationData;
using EFDataAccessLibrary.DataAccess;
using EFDataAccessLibrary.Enums;
using EFDataAccessLibrary.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Core.Repositories
{
    public class TestJigRepository
    {
        private readonly IDbContextFactory<TestJigContext> _dbContextFactory;
        private readonly ILogger<TestJigRepository> _logger;
        private readonly JSONConfiguration _jsonConfiguration;

        public TestJigRepository(ILogger<TestJigRepository> logger, IDbContextFactory<TestJigContext> dbContextFactory, IOptions<JSONConfiguration> options)
        {
            _logger = logger;
            _dbContextFactory = dbContextFactory;
            _jsonConfiguration = options.Value;
        }

        #region Test
        public async Task<Test> GetTestById(Guid id)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.Tests.FirstOrDefaultAsync(x => x.TestId == id);
            };
        }

        public async Task UpdateTest(Test test)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                test.TestResults = null;
                ctx.Tests.Update(test);
                await ctx.SaveChangesAsync();
            }
        }

        public async Task AddTest(Test newTest)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                newTest.TestResults = null;
                ctx.Tests.Add(newTest);
                await ctx.SaveChangesAsync();
            }
        }
        #endregion

        #region Test result
        public async Task<TestResults> GetTestResultByTestId(Guid id)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                _logger.LogInformation("Test ID :  {id}",id);
                return await ctx.TestResults.FirstOrDefaultAsync(x => x.TestId == id);
            };
        }

        public async Task UpdateTestResult(TestResults testResults)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                ctx.Tests = null;
                ctx.TestResults.Update(testResults);
                await ctx.SaveChangesAsync();
            }
        }

        public async Task AddTestResult(TestResults newTestResult)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                ctx.Tests = null;
                ctx.TestResults.Add(newTestResult);
                await ctx.SaveChangesAsync();
            }
        }
        #endregion

        #region Serial Port Configuration
        public async Task<SerialPortConfiguration?> GetSerialPortConfiguration(SerialPortTypes serialPortTypes)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.SerialPortConfigurations.FirstOrDefaultAsync(x => x.SerialPortType == serialPortTypes);
            };
        }

        public async Task UpdateSerialPortConfiguration(SerialPortConfiguration serialPortConfiguration)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                ctx.SerialPortConfigurations.Update(serialPortConfiguration);
                await ctx.SaveChangesAsync();
            }
        }
        #endregion

        #region Users
        public async Task CreateUser(User newUser)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                ctx.Users.Add(newUser);
                await ctx.SaveChangesAsync();
            }
        }

        public async Task DeleteUser(Guid Id)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                var user = await ctx.Users.FirstOrDefaultAsync(x => x.UserId == Id);
                ctx.Users.Remove(user);
                await ctx.SaveChangesAsync();
            }
        }

        public async Task<User> GetUser(string Username, string passwordHash)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.Users.FirstOrDefaultAsync(x => x.UserName == Username && x.Password == passwordHash);
            };
        }

        public async Task<User> GetUserByUsername(string Username)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.Users.FirstOrDefaultAsync(x => x.UserName == Username);
            };
        }

        public async Task<List<User>> GetAllUsers()
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.Users.Where(x => x.UserTypes == UserTypes.TestUser).ToListAsync();
            };
        }
        #endregion

        #region Serial Numbers
        public async Task<SerialNumber> GetNextSerialNumber()
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.SerialNumbers.Where(x => x.SerialNumberWrittenToOTP == false && x.SerialNumberFetched == false).FirstAsync();
            };
        }

        public async Task<SerialNumber?> GetNextSerialNumberOrNull()
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.SerialNumbers.Where(x => x.SerialNumberWrittenToOTP == false && x.SerialNumberFetched == false).FirstOrDefaultAsync();
            };
        }

        public async Task<int> GetUnusedSerialNumbersCount()
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                var SerialNumbers = await ctx.SerialNumbers.Where(x => x.SerialNumberWrittenToOTP == false && x.SerialNumberFetched == false).ToListAsync();
                return SerialNumbers.Count;
            };
        }

        /// <summary>
        /// Add new serial number to the DB
        /// </summary>
        /// <param name="newSerialNumber"></param>
        /// <returns></returns>
        public async Task AddSerialNumber(SerialNumber newSerialNumber)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                ctx.SerialNumbers.Add(newSerialNumber);
                await ctx.SaveChangesAsync();
            };
        }


        /// <summary>
        /// Get serial number record(row) from db where SerialNumber column == Provided SerialNumber
        /// </summary>
        /// <param name="serialNo">Serial number of record</param>
        /// <returns>Serial number row</returns>
        public async Task<SerialNumber> GetSerialNumber(string serialNo)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.SerialNumbers.Where(x => x.SerialNo == serialNo).FirstAsync();
            };
        }


        /// <summary>
        /// Method to update field for given row(serial number/unit)
        /// </summary>
        /// <param name="serialNumber"></param>
        /// <returns></returns>
        public async Task UpdateSerialNumber(SerialNumber serialNumber)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                ctx.SerialNumbers.Update(serialNumber);
                await ctx.SaveChangesAsync();
            }
        }

        public async Task<List<SyncUsedSerialNumbersDTO>> GetAssignedSerialNumbersToBeSync()
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.SerialNumbers.Where(x => x.SyncStatus == false && x.SerialNumberFetched == true && x.SerialNumberWrittenToOTP == true)
                    .Select(x => new SyncUsedSerialNumbersDTO
                    {
                        MessageID = "ASA110Credentials",
                        SerialNumber = x.SerialNo,
                        PacNumber = x.Pac,
                        Key = x.Key,
                        ProductID = _jsonConfiguration.JigConfiguration.ProductCode,
                        UsedCred = 1
                    })
                    .Take(25)
                    .ToListAsync(); 
            }
        }

        #endregion

        #region Counter 
        public async Task<Counter> GetCounter()
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                return await ctx.Counter.FirstAsync();
            };
        }

        public async Task UpdateCounter(Counter counter)
        {
            using (var ctx = await _dbContextFactory.CreateDbContextAsync())
            {
                ctx.Counter.Update(counter);
                await ctx.SaveChangesAsync();
            }
        }
        #endregion
    }
}
