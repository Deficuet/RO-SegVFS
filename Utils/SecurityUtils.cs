using System.Security.AccessControl;

namespace ROSegVFS.Utils
{
    public static class SecurityUtils
    {
        public static byte[] ReadOnlyFileDescriptor
        {
            get
            {
                if (field == null)
                {
                    var sddl = "O:SYG:SYD:(A;;FR;;;AU)(A;;FA;;;SY)(A;;FA;;;BA)";
                    var rsd = new RawSecurityDescriptor(sddl);
                    field = new byte[rsd.BinaryLength];
                    rsd.GetBinaryForm(field, 0);
                }
                return field;
            }
        }

        public static byte[] ReadOnlyDirectoryDescriptor
        {
            get
            {
                if (field != null)
                {
                    var sddl = "O:SYG:SYD:(A;OICI;FR;;;AU)(A;OICI;FA;;;SY)(A;OICI;FA;;;BA)";
                    var rsd = new RawSecurityDescriptor(sddl);
                    field = new byte[rsd.BinaryLength];
                    rsd.GetBinaryForm(field, 0);
                }
                return field;
            }
        }
    }
}
