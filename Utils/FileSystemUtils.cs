using System.IO;
using System.Security.AccessControl;

namespace ROVFS.Utils
{
    public static class FileSystemUtils
    {
        public static FileAttributes GetFileAttributes(bool isDirectory)
        {
            return isDirectory ? FileAttributes.Directory : FileAttributes.Normal | FileAttributes.ReadOnly;
        }

        private const string ReadOnlyFileDescriptorString = "O:SYG:SYD:(A;;FR;;;AU)(A;;FA;;;SY)(A;;FA;;;BA)";
        private const string ReadOnlyDirectoryDescriptorString = "O:SYG:SYD:(A;OICI;FR;;;AU)(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)";

        private static byte[] GetSecurityDescriptor(string descriptorString)
        {
            var securityDescriptor = new RawSecurityDescriptor(descriptorString);
            var binaryForm = new byte[securityDescriptor.BinaryLength];
            securityDescriptor.GetBinaryForm(binaryForm, 0);
            return binaryForm;
        }

        public static byte[] ReadOnlyFileDescriptor = GetSecurityDescriptor(ReadOnlyFileDescriptorString);
        public static byte[] ReadOnlyDirectoryDescriptor = GetSecurityDescriptor(ReadOnlyDirectoryDescriptorString);
    }
}
