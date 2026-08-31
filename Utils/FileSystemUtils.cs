using System.IO;

namespace ROVFS.Utils
{
    public static class FileSystemUtils
    {
        public static FileAttributes GetFileAttributes(bool isDirectory)
        {
            return isDirectory ? FileAttributes.Directory : FileAttributes.Normal;
        }
    }
}
