using ROSegVFS.Data;
using ROSegVFS.Utils;
using Fsp;

namespace ROSegVFS.Core
{
    public class APFSService : Service
    {
        private const string SERVICE_NAME = "APFS-Service";
        private const string FS_DATA_PATH = "APFS.json";

        private const uint DEBUG_LOG_ENABLED = 1;
        private const string VOLUME_LABEL = "APFS";
        private const string VOLUME_LETTER = "P:";
        private const bool SYNCHRONIZED = false;

        private FileSystemHost? _host;

        public APFSService() : base(SERVICE_NAME)
        {

        }

        protected override int ExceptionHandler(Exception ex)
        {
            Logging.LogE("APFSService", $"Exception: {ex}");
            return FileSystemBase.STATUS_SUCCESS;
        }

        protected override void OnStart(string[] Args)
        {
            var fsMgr = JsonUtils.DeserializeLargeFile<FileSystemManager>(FS_DATA_PATH);
            var fs = new ReadOnlySegmentationFileSystem(VOLUME_LABEL, fsMgr);
            _host = new FileSystemHost(fs);
            if (_host.Mount(VOLUME_LETTER, null, SYNCHRONIZED, DEBUG_LOG_ENABLED) < 0)
            {
                throw new IOException($"Failed to mount {VOLUME_LABEL} on {VOLUME_LETTER}");
            }
            Logging.LogI(SERVICE_NAME, $"Mounted {VOLUME_LABEL} on {VOLUME_LETTER}");
        }

        protected override void OnStop()
        {
            if (_host != null)
            {
                _host.Unmount();
                Logging.LogI(SERVICE_NAME, $"Unmounted {VOLUME_LABEL} from {VOLUME_LETTER}");
            }
            _host = null;
        }
    }
}
