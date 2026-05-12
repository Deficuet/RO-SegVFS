using System.Text;

namespace ROSegVFS.Utils
{
    public static class Logging
    {
        public static void Init()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Console.OutputEncoding = new UTF8Encoding(false);
            Log(Level.D, "Logging", $"Logging initialized.");
        }

        public enum Level
        {
            V,
            D,
            I,
            W,
            E,
        }

        public static void Log(Level level, string tag, object message)
        {
            string prefix; string annotation;
            switch (level)
            {
                case Level.E:
                    prefix = "\x1b[91m";
                    annotation = " E/";
                    break;
                case Level.W:
                    prefix = "\x1b[93m";
                    annotation = " W/";
                    break;
                case Level.V:
                    prefix = "\x1b[0m";
                    annotation = " V/";
                    break;
                case Level.D:
                    prefix = "\x1b[96m";
                    annotation = " D/";
                    break;
                case Level.I:
                    prefix = "\x1b[92m";
                    annotation = " I/";
                    break;
                default:
                    prefix = "\x1b[95m";
                    annotation = " U/";
                    break;
            }
            var sb = new StringBuilder()
                .Append(prefix)
                .Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"))
                .Append(annotation)
                .Append(message)
                .Append("\x1b[0m");
            Console.WriteLine(sb.ToString());
        }

        public static void LogV(string tag, object message)
        {
            Log(Level.V, tag, message);
        }

        public static void LogD(string tag, object message)
        {
            Log(Level.D, tag, message);
        }

        public static void LogI(string tag, object message)
        {
            Log(Level.I, tag, message);
        }

        public static void LogW(string tag, object message)
        {
            Log(Level.W, tag, message);
        }

        public static void LogE(string tag, object message)
        {
            Log(Level.E, tag, message);
        }
    }
}
