using System;

namespace ROVFS.Data
{
    public interface IFileSystemDataManager<TFileEntry, TDirectoryView, TFileContext, TEntryKey>
        where TFileEntry : notnull, FileSystemNode
        where TDirectoryView : notnull, DirectoryViewBase<TFileEntry, TDirectoryView, TEntryKey>
        where TFileContext : notnull
        where TEntryKey : notnull, IEquatable<TEntryKey>
    {
        bool TryCheckNodeExists(string fullPath, out bool isDirectory);
        bool TryResolveFile(string fullPath, out TFileEntry fileEntry);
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
        void CloseContext(object entry, object context);
        void OnUnmounted(object host);
    }
}
