using Microsoft.Win32.SafeHandles;

namespace ROVFS.Data
{
    public interface IFileSystemDataManager<TFileEntry, TDirectoryView>
        where TFileEntry : FileEntryBase
        where TDirectoryView : DirectoryViewBase<TFileEntry, TDirectoryView>
    {
        bool TryCheckNodeExists(string fullPath, out bool isDirectory);
        bool TryResolveFile(string fullPath, out TFileEntry node);
        bool TryResolveDirectory(string fullPath, out TDirectoryView directoryView);
        Fsp.Interop.FileInfo GetFileInfoFromFileEntry(TFileEntry fileEntry);
        Fsp.Interop.FileInfo GetFileInfoFromDirectoryView(TDirectoryView directoryView);
        void LogException(Exception ex);
        ulong GetVolumeCreationTime();
        ulong GetTotalSize();
        string GetVolumeLabel();
        byte[] GetSecurity(bool isDirectory);
        bool TryGetFileHandle(TFileEntry entry, out SafeFileHandle handle, out int status);
        void OnUnmounted(object host);
    }
}
