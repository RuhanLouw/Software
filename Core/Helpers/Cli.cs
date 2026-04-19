using CliWrap;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory.Database;

namespace Core.Helpers
{
    public static class Cli
    {
        public static CliWrap.Command Wrap(string targetFilePath) => new(targetFilePath);
    }
}
