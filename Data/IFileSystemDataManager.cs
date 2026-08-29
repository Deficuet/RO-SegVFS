using Microsoft.Win32.SafeHandles;

namespace ROVFS.Data
{
    public interface IFileSystemDataManager<TFileEntry, TDirectoryView, TFileContext>
        where TFileEntry : FileSystemNode
        where TDirectoryView : DirectoryViewBase<TFileEntry, TDirectoryView>
        where TFileContext : notnull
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
        bool TryGetFileContext(TFileEntry entry, out TFileContext handle, out int status);
        int ReadFile(TFileEntry entry, TFileContext context, IntPtr Buffer, ulong Offset, uint Length, out uint BytesTransferred);
        void OnUnmounted(object host);
    }
}
