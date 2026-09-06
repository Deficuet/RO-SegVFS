using Fsp;
using Fsp.Interop;
using ROVFS.Data;
using ROVFS.Utils;
using System;
using System.Collections.Generic;
using System.Security.AccessControl;

namespace ROVFS.Core
{
    public class ReadOnlyFileSystem<TFileEntry, TDirectoryView, TFileContext, TDirectoryContext, TEntryKey> : FileSystemBase
        where TFileEntry : notnull, FileSystemNode
        where TDirectoryView : notnull, DirectoryViewBase<TFileEntry, TDirectoryView, TEntryKey>
        where TFileContext : notnull
        where TDirectoryContext : notnull
        where TEntryKey : notnull, IEquatable<TEntryKey>
    {
        private const int ALLOCATION_UNIT = 4096;

        // NT specific access bits that imply intent to modify; the kernel maps
        // GENERIC_READ/GENERIC_WRITE to specific bits before they reach user mode.
        private const uint WriteAccessMask =
            (uint)(FileSystemRights.WriteData |                   // FILE_WRITE_DATA / FILE_ADD_FILE
                   FileSystemRights.AppendData |                  // FILE_APPEND_DATA / FILE_ADD_SUBDIRECTORY
                   FileSystemRights.WriteExtendedAttributes |     // FILE_WRITE_EA
                   FileSystemRights.WriteAttributes |             // FILE_WRITE_ATTRIBUTES
                   FileSystemRights.Delete |                      // DELETE
                   FileSystemRights.ChangePermissions |           // WRITE_DAC
                   FileSystemRights.TakeOwnership);               // WRITE_OWNER

        private readonly IFileSystemDataManager<TFileEntry, TDirectoryView, TFileContext, TDirectoryContext, TEntryKey> _fsMgr;

        public ReadOnlyFileSystem(IFileSystemDataManager<TFileEntry, TDirectoryView, TFileContext, TDirectoryContext, TEntryKey> fileSystemManager)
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
            host.FileInfoTimeout = 60000;
            host.CaseSensitiveSearch = false;
            host.CasePreservedNames = true;
            host.UnicodeOnDisk = true;
            host.PersistentAcls = true;
            host.PostCleanupWhenModifiedOnly = true;
            host.PassQueryDirectoryPattern = true;
            host.FlushAndPurgeOnCleanup = false;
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
            FileAttributes = (uint)FileSystemUtils.GetFileAttributes(isDirectory);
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
            if ((GrantedAccess & WriteAccessMask) != 0)
            {
                return STATUS_ACCESS_DENIED;
            }
            if (_fsMgr.TryResolveFile(FileName, out var fileNode))
            {
                FileNode = fileNode;
                FileInfo = _fsMgr.GetFileInfoFromFileEntry(fileNode);
                if (_fsMgr.TryGetFileContext(fileNode, out var context, out var status))
                {
                    FileDesc = context;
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
                FileDesc = _fsMgr.CreateDirectoryContext(dirView, FileName);
                return STATUS_SUCCESS;
            }
            return STATUS_OBJECT_NAME_NOT_FOUND;
        }

        public override int Read(object FileNode, object FileDesc, IntPtr Buffer, ulong Offset, uint Length, out uint BytesTransferred)
        {
            BytesTransferred = 0;
            if (FileNode is null || FileDesc is null)
            {
                return STATUS_INVALID_PARAMETER;
            }
            if (FileNode is not TFileEntry entry || FileDesc is not TFileContext context)
            {
                return STATUS_OBJECT_TYPE_MISMATCH;
            }
            return _fsMgr.ReadFile(entry, context, Buffer, Offset, Length, out BytesTransferred);
        }

        public override void Close(object FileNode, object FileDesc)
        {
            _fsMgr.CloseContext(FileNode, FileDesc);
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
            if (FileNode is not TDirectoryView dirView)
            {
                return false;
            }
            if (FileDesc is not TDirectoryContext dirContext)
            {
                return false;
            }
            Context ??= dirView.GetEntryInfoEnumerable(Marker, Pattern).GetEnumerator();
            if (Context is not IEnumerator<(TEntryKey entryKey, bool isDirectory)> entryIter)
            {
                return false;
            }
            while (entryIter.MoveNext())
            {
                var (entryKey, isDirectory) = entryIter.Current;
                FileName = dirView.GetEntryName(entryKey);
                var fullPath = _fsMgr.GetChildFullPath(dirContext, FileName);
                if (isDirectory)
                {
                    if (_fsMgr.TryResolveDirectory(fullPath, out var subDirView))
                    {
                        FileInfo = _fsMgr.GetFileInfoFromDirectoryView(subDirView);
                        return true;
                    }
                }
                else
                {
                    if (_fsMgr.TryResolveFile(fullPath, out var fileEntry))
                    {
                        FileInfo = _fsMgr.GetFileInfoFromFileEntry(fileEntry);
                        return true;
                    }
                }
            }
            return false;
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
