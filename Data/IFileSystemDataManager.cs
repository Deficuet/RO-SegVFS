using System;

namespace ROVFS.Data
{
    public interface IFileSystemDataManager<TFileEntry, TDirectoryView, TFileContext, TDirectoryContext, TEntryKey>
        where TFileEntry : notnull, FileSystemNode
        where TDirectoryView : notnull, DirectoryViewBase<TFileEntry, TDirectoryView, TEntryKey>
        where TFileContext : notnull
        where TDirectoryContext : notnull
        where TEntryKey : notnull, IEquatable<TEntryKey>
    {
        /// <summary>
        /// Checks whether a node exists by full path.
        /// Expected implementation: flat dictionary lookup keyed by full path, not a multi-level tree walk.
        /// </summary>
        bool TryCheckNodeExists(string fullPath, out bool isDirectory);

        /// <summary>
        /// Resolves a file node by full path.
        /// Expected implementation: flat dictionary lookup keyed by full path, not a multi-level tree walk.
        /// </summary>
        bool TryResolveFile(string fullPath, out TFileEntry fileEntry);

        /// <summary>
        /// Resolves a directory view by full path.
        /// Expected implementation: flat dictionary lookup keyed by full path, not a multi-level tree walk.
        /// </summary>
        bool TryResolveDirectory(string fullPath, out TDirectoryView directoryView);
        Fsp.Interop.FileInfo GetFileInfoFromFileEntry(TFileEntry fileEntry);
        Fsp.Interop.FileInfo GetFileInfoFromDirectoryView(TDirectoryView directoryView);
        void LogException(Exception ex);
        ulong GetVolumeCreationTime();
        ulong GetTotalSize();
        string GetVolumeLabel();
        byte[] GetSecurity(bool isDirectory);
        bool TryGetFileContext(TFileEntry entry, out TFileContext handle, out int status);

        /// <summary>
        /// Creates the FileDesc for an opened directory. The context is opaque to the framework;
        /// it is handed back to <see cref="GetChildFullPath"/> during directory enumeration and
        /// passed as-is to <see cref="CloseContext(object, object)"/>.
        /// </summary>
        TDirectoryContext CreateDirectoryContext(TDirectoryView directoryView, string directoryPath);

        /// <summary>
        /// Joins a child entry name onto the directory's path, producing the full path
        /// convention used by this data manager. Must handle the root directory, whose
        /// path is "\\", without producing doubled backslashes.
        /// </summary>
        string GetChildFullPath(TDirectoryContext directoryContext, string entryName);
        int ReadFile(TFileEntry entry, TFileContext context, IntPtr Buffer, ulong Offset, uint Length, out uint BytesTransferred);
        void CloseContext(object entry, object context);
        void OnUnmounted(object host);
    }
}
