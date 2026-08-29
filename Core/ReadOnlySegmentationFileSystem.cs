using Fsp;
using Fsp.Interop;
using Microsoft.Win32.SafeHandles;
using ROVFS.Data;
using ROVFS.Utils;
using System.ComponentModel;

namespace ROVFS.Core
{
    public class ReadOnlySegmentationFileSystem<TFileEntry, TDirectoryView> : FileSystemBase
        where TFileEntry : FileEntryBase
        where TDirectoryView : DirectoryViewBase<TFileEntry, TDirectoryView>
    {
        private const int ALLOCATION_UNIT = 4096;

        private static FileAttributes GetFileAttributes(bool isDirectory)
        {
            return isDirectory ? FileAttributes.Directory : FileAttributes.Normal;
        }

        private readonly IFileSystemDataManager<TFileEntry, TDirectoryView> _fsMgr;

        public ReadOnlySegmentationFileSystem(IFileSystemDataManager<TFileEntry, TDirectoryView> fileSystemManager)
        {
            _fsMgr = fileSystemManager;
        }

        public override int ExceptionHandler(Exception ex)
        {
            _fsMgr.LogException(ex);
            int hresult = ex.HResult;
            if ((hresult & 0xFFFF0000) == 0x80070000)
            {
                return NtStatusFromWin32((uint)hresult & 0xFFFF);
            }
            return STATUS_UNEXPECTED_IO_ERROR;
        }

        public override int Init(object Host)
        {
            var host = Host as FileSystemHost;
            if (host == null)
            {
                return STATUS_INVALID_PARAMETER;
            }
            host.SectorSize = ALLOCATION_UNIT;
            host.SectorsPerAllocationUnit = 1;
            host.MaxComponentLength = 255;
            host.FileInfoTimeout = 1000;
            host.CaseSensitiveSearch = true;
            host.CasePreservedNames = true;
            host.UnicodeOnDisk = true;
            host.PersistentAcls = true;
            host.PostCleanupWhenModifiedOnly = true;
            host.PassQueryDirectoryPattern = true;
            host.FlushAndPurgeOnCleanup = true;
            host.VolumeCreationTime = _fsMgr.GetVolumeCreationTime();
            host.VolumeSerialNumber = 0;
            return STATUS_SUCCESS;
        }

        public override int GetVolumeInfo(out VolumeInfo VolumeInfo)
        {
            VolumeInfo = new VolumeInfo()
            {
                TotalSize = _fsMgr.GetTotalSize(),
                FreeSize = 0
            };
            VolumeInfo.SetVolumeLabel(_fsMgr.GetVolumeLabel());
            return STATUS_SUCCESS;
        }

        public override int GetSecurityByName(string FileName, out uint FileAttributes, ref byte[] SecurityDescriptor)
        {
            if (!_fsMgr.TryCheckNodeExists(FileName, out var isDirectory))
            {
                FileAttributes = 0;
                return STATUS_OBJECT_NAME_NOT_FOUND;
            }
            FileAttributes = (uint)GetFileAttributes(isDirectory);
            if (SecurityDescriptor != null)
            {
                SecurityDescriptor = _fsMgr.GetSecurity(isDirectory);
            }
            return STATUS_SUCCESS;
        }

        public override int Open(
            string FileName, uint CreateOptions, uint GrantedAccess,
            out object FileNode, out object FileDesc, out Fsp.Interop.FileInfo FileInfo, out string NormalizedName)
        {
            FileNode = default!;
            FileDesc = default!;
            FileInfo = default!;
            NormalizedName = default!;
            if ((GrantedAccess & (uint)FileAccess.Write) != 0)
            {
                return STATUS_ACCESS_DENIED;
            }
            if (_fsMgr.TryResolveFile(FileName, out var fileNode))
            {
                FileNode = fileNode;
                FileInfo = _fsMgr.GetFileInfoFromFileEntry(fileNode);
                if (_fsMgr.TryGetFileHandle(fileNode, out var handle, out var status))
                {
                    FileDesc = handle;
                    return STATUS_SUCCESS;
                }
                else
                {
                    return status;
                }
            }
            if (_fsMgr.TryResolveDirectory(FileName, out var dirView))
            {
                FileNode = dirView;
                FileInfo = _fsMgr.GetFileInfoFromDirectoryView(dirView);
                FileDesc = null!;
                return STATUS_SUCCESS;
            }
            return STATUS_OBJECTID_NOT_FOUND;
        }

        public override int Read(object FileNode, object FileDesc, IntPtr Buffer, ulong Offset, uint Length, out uint BytesTransferred)
        {
            BytesTransferred = 0;
            if (FileNode is null || FileDesc is null)
            {
                return STATUS_INVALID_PARAMETER;
            }
            if (FileNode is not TFileEntry entry || FileDesc is not SafeFileHandle handle)
            {
                return STATUS_OBJECT_TYPE_MISMATCH;
            }
            if (handle.IsInvalid || handle.IsClosed)
            {
                return STATUS_INVALID_HANDLE;
            }
            ulong fileSize = (ulong)entry.GetFileSize();
            ulong fileOffset = (ulong)entry.GetFileOffset();
            if (Offset >= fileSize)
            {
                return STATUS_SUCCESS;
            }
            var count = (uint)Math.Min(fileSize - Offset, Length);
            try
            {
                BytesTransferred = Win32RandomAccess.Read(
                    handle,
                    Buffer,
                    count,
                    fileOffset + Offset);
                return STATUS_SUCCESS;
            }
            catch (Win32Exception win32ex)
            {
                return NtStatusFromWin32((uint)win32ex.NativeErrorCode);
            }
            catch (ObjectDisposedException)
            {
                return STATUS_INVALID_HANDLE;
            }
            catch (Exception ex) 
            {
                _fsMgr.LogException(ex);
                return STATUS_UNEXPECTED_IO_ERROR;
            }
        }

        public override void Close(object FileNode, object FileDesc)
        {
            if (FileDesc is not null && FileDesc is SafeFileHandle handle)
            {
                handle.Dispose();
            }
        }

        public override int GetFileInfo(object FileNode, object FileDesc, out Fsp.Interop.FileInfo FileInfo)
        {
            FileInfo = default!;
            if (FileNode is null)
            {
                return STATUS_INVALID_PARAMETER_1;
            }
            if (FileNode is TFileEntry fileNode)
            {
                FileInfo = _fsMgr.GetFileInfoFromFileEntry(fileNode);
                return STATUS_SUCCESS;
            }
            if (FileNode is TDirectoryView dirNode)
            {
                FileInfo = _fsMgr.GetFileInfoFromDirectoryView(dirNode);
                return STATUS_SUCCESS;
            }
            return STATUS_OBJECT_TYPE_MISMATCH;
        }

        public override int GetSecurity(object FileNode, object FileDesc, ref byte[] SecurityDescriptor)
        {
            if (FileNode is null)
            {
                return STATUS_INVALID_PARAMETER_1;
            }
            if (FileNode is TFileEntry)
            {
                SecurityDescriptor = _fsMgr.GetSecurity(false);
                return STATUS_SUCCESS;
            }
            if (FileNode is TDirectoryView)
            {
                SecurityDescriptor = _fsMgr.GetSecurity(true);
                return STATUS_SUCCESS;
            }
            return STATUS_OBJECT_TYPE_MISMATCH;
        }

        public override bool ReadDirectoryEntry(
            object FileNode, object FileDesc,
            string Pattern, string Marker, ref object Context,
            out string FileName, out Fsp.Interop.FileInfo FileInfo)
        {
            FileName = default!;
            FileInfo = default!;
            if (FileNode is null || FileNode is not TDirectoryView dirView)
            {
                return false;
            }
            if (Context is null)
            {
                int fileNameIndex = 0;
                if (Marker is not null)
                {
                    fileNameIndex = dirView.GetEntryNameIndex(Marker);
                }
                var iter =
                    from index in Enumerable.Range(fileNameIndex, dirView.GetEntryCount() - fileNameIndex)
                    where Pattern is null || dirView.CheckEntryMatch(index, Pattern)
                    select index;
                Context = iter.GetEnumerator();
            }
            if (Context is not IEnumerator<int> indexIter)
            {
                return false;
            }
            if (indexIter.MoveNext())
            {
                int index = indexIter.Current;
                var (entryName, isDirectory) = dirView.GetEntryInfo(index);
                FileName = entryName;
                if (isDirectory)
                {
                    var subDirView = dirView.GetSubDirectoryView(entryName);
                    FileInfo = _fsMgr.GetFileInfoFromDirectoryView(subDirView);
                }
                else
                {
                    var fileEntry = dirView.GetFileEntry(entryName);
                    FileInfo = _fsMgr.GetFileInfoFromFileEntry(fileEntry);
                }
                return true;
            }
            else
            {
                return false;
            }
        }

        public override void Unmounted(object Host)
        {
            _fsMgr.OnUnmounted(Host);
        }

        public override int Create(
            string FileName, uint CreateOptions, uint GrantedAccess, uint FileAttributes, 
            byte[] SecurityDescriptor, ulong AllocationSize, 
            out object FileNode, out object FileDesc, out Fsp.Interop.FileInfo FileInfo, out string NormalizedName)
        {
            FileNode = default!;
            FileDesc = default!;
            FileInfo = default!;
            NormalizedName = default!;
            return STATUS_ACCESS_DENIED;
        }

        public override int Write(
            object FileNode, object FileDesc, IntPtr Buffer, ulong Offset, uint Length, 
            bool WriteToEndOfFile, bool ConstrainedIo, 
            out uint BytesTransferred, out Fsp.Interop.FileInfo FileInfo)
        {
            BytesTransferred = 0;
            FileInfo = default!;
            return STATUS_ACCESS_DENIED;
        }

        public override int Rename(object FileNode, object FileDesc, string FileName, string NewFileName, bool ReplaceIfExists)
        {
            return STATUS_ACCESS_DENIED;
        }

        public override int SetDelete(object FileNode, object FileDesc, string FileName, bool DeleteFile)
        {
            return STATUS_ACCESS_DENIED;
        }
    }
}
