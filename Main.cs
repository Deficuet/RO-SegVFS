using ROSegVFS.Core;
using ROSegVFS.Utils;

namespace ROSegVFS
{
    public static class MainClass
    {
        public static void Main()
        {
            Logging.Init();
            Environment.ExitCode = new APFSService().Run();
        }
    }
}
