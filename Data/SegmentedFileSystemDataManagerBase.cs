using Fsp;
using Fsp.Interop;
using Microsoft.Win32.SafeHandles;
using ROVFS.Utils;
using System;
using System.ComponentModel;

namespace ROVFS.Data
{
    public abstract class SegmentedFileSystemDataManagerBase<TFileEntry, TDirectoryView, TDirectoryContext, TEntryKey>
        : IFileSystemDataManager<TFileEntry, TDirectoryView, SafeFileHandle, TDirectoryContext, TEntryKey>
        where TFileEntry : notnull, SegmentedFileEntryBase
        where TDirectoryView : notnull, DirectoryViewBase<TFileEntry, TDirectoryView, TEntryKey>
        where TDirectoryContext : notnull
        where TEntryKey : notnull, IEquatable<TEntryKey>
    {
        public int ReadFile(
            TFileEntry entry, SafeFileHandle context, 
            IntPtr Buffer, ulong Offset, uint Length, 
            out uint BytesTransferred)
        {
            BytesTransferred = 0;
            if (context.IsInvalid || context.IsClosed)
            {
                return FileSystemBase.STATUS_INVALID_HANDLE;
            }
            var fileSize = entry.FileSize;
            if (Offset >= fileSize)
            {
                return FileSystemBase.STATUS_END_OF_FILE;
            }
            var fileOffset = entry.BackingFileOffset;
            uint count = (uint)Math.Min(Length, fileSize - Offset);
            try
            {
                BytesTransferred = Win32RandomAccess.Read(context, Buffer, count, fileOffset + Offset);
                return FileSystemBase.STATUS_SUCCESS;
            }
            catch (Win32Exception win32ex)
            {
                return FileSystemBase.NtStatusFromWin32((uint)win32ex.NativeErrorCode);
            }
            catch (ObjectDisposedException)
            {
                return FileSystemBase.STATUS_INVALID_HANDLE;
            }
            catch (Exception ex)
            {
                LogException(ex);
                return FileSystemBase.STATUS_UNEXPECTED_IO_ERROR;
            }
        }

        public void CloseContext(object entry, object context)
        {
            if (context is SafeFileHandle handle && !handle.IsInvalid && !handle.IsClosed)
            {
                handle.Dispose();
            }
        }

        public abstract FileInfo GetFileInfoFromDirectoryView(TDirectoryView directoryView);
        public abstract FileInfo GetFileInfoFromFileEntry(TFileEntry fileEntry);
        public abstract byte[] GetSecurity(bool isDirectory);
        public abstract ulong GetTotalSize();
        public abstract ulong GetVolumeCreationTime();
        public abstract string GetVolumeLabel();
        public abstract void LogException(Exception ex);
        public abstract void OnUnmounted(object host);
        public abstract bool TryCheckNodeExists(string fullPath, out bool isDirectory);
        public abstract bool TryGetFileContext(TFileEntry entry, out SafeFileHandle handle, out int status);
        public abstract bool TryResolveDirectory(string fullPath, out TDirectoryView directoryView);
        public abstract bool TryResolveFile(string fullPath, out TFileEntry node);
        public abstract TDirectoryContext CreateDirectoryContext(TDirectoryView directoryView, string directoryPath);
        public abstract string GetChildFullPath(TDirectoryContext directoryContext, string entryName);
    }
}
