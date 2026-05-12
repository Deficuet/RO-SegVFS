using ROSegVFS.Data;
using ROSegVFS.Utils;
using Fsp;
using Fsp.Interop;
using Microsoft.VisualBasic;
using NaturalSort.Extension;
using System.IO.Enumeration;
using System.IO.MemoryMappedFiles;
using System.Runtime.CompilerServices;

namespace ROSegVFS.Core
{
    public class ReadOnlySegmentationFileSystem(
        string label,
        FileSystemManager fsMgr) : FileSystemBase
    {
        private const int ALLOCATION_UNIT = 4096;

        private readonly string _label = label;
        private readonly FileSystemManager _fsMgr = fsMgr;

        private readonly Dictionary<string, Dictionary<string, MemoryMappedFile>> hostFileMap = [];

        private MemoryMappedFile GetHostFileMMF(FileNode.FileEntry entry)
        {
            if (!hostFileMap.TryGetValue(entry.PackageName, out var mmfMap))
            {
                mmfMap = [];
                hostFileMap.Add(entry.PackageName, mmfMap);
            }
            if (!mmfMap.TryGetValue(entry.ResName, out var mmf))
            {
                var hostPath = Path.Combine(_fsMgr.HostFileRoot, entry.PackageName, entry.ResName);
                mmf = MemoryMappedFile.CreateFromFile(hostPath, FileMode.Open, null, 0, MemoryMappedFileAccess.Read);
                mmfMap.Add(entry.ResName, mmf);
            }
            return mmf;
        }

        private MemoryMappedViewAccessor GetMemoryViewAccessor(FileNode.FileEntry entry)
        {
            var mmf = GetHostFileMMF(entry);
            return mmf.CreateViewAccessor(entry.FileOffset, entry.FileSize, MemoryMappedFileAccess.Read);
        }

        private static FileAttribute GetAttribute(bool isDirectory)
        {
            return isDirectory ? FileAttribute.Directory : FileAttribute.Normal;
        }

        private Fsp.Interop.FileInfo GetFileInfoFromNode(FileNode node, bool isDirectory)
        {
            var info = new Fsp.Interop.FileInfo()
            {
                FileAttributes = (uint)GetAttribute(isDirectory),
                ReparseTag = 0,
                HardLinks = 0,
                EaSize = 0,
                IndexNumber = node.IndexNumber
            };
            if (node is FileNode.FileEntry entry)
            {
                info.AllocationSize = (ulong)entry.FileSize;
                info.FileSize = (ulong)entry.FileSize;
                info.CreationTime = _fsMgr.PackageTimestampMap[entry.PackageName];
                info.LastAccessTime = _fsMgr.PackageTimestampMap[entry.PackageName];
                info.LastWriteTime = _fsMgr.PackageTimestampMap[entry.PackageName];
                info.ChangeTime = _fsMgr.PackageTimestampMap[entry.PackageName];
            }
            else
            {
                info.AllocationSize = 0;
                info.FileSize = 0;
                info.CreationTime = _fsMgr.GlobalTimestamp;
                info.LastAccessTime = _fsMgr.GlobalTimestamp;
                info.LastWriteTime = _fsMgr.GlobalTimestamp;
                info.ChangeTime = _fsMgr.GlobalTimestamp;
            }
            return info;
        }

        public override int ExceptionHandler(Exception ex)
        {
            Logging.LogE(_label, ex.Message);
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
            host.VolumeCreationTime = _fsMgr.GlobalTimestamp;
            host.VolumeSerialNumber = 0;
            return STATUS_SUCCESS;
        }

        public override int GetVolumeInfo(out VolumeInfo VolumeInfo)
        {
            VolumeInfo = new VolumeInfo()
            {
                TotalSize = _fsMgr.TotalSize,
                FreeSize = 0
            };
            VolumeInfo.SetVolumeLabel(_label);
            return STATUS_SUCCESS;
        }

        public override int GetSecurityByName(string FileName, out uint FileAttributes, ref byte[] SecurityDescriptor)
        {
            if (!_fsMgr.TryResolveNode(FileName, out var _, out var isDirectory))
            {
                FileAttributes = 0;
                return STATUS_NOT_FOUND;
            }
            FileAttributes = (uint)GetAttribute(isDirectory);
            if (SecurityDescriptor != null)
            {
                SecurityDescriptor = isDirectory ? SecurityUtils.ReadOnlyDirectoryDescriptor : SecurityUtils.ReadOnlyFileDescriptor;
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
            if (!_fsMgr.TryResolveNode(FileName, out var node, out var isDirectory))
            {
                return STATUS_NOT_FOUND;
            }
            FileNode = node;
            FileInfo = GetFileInfoFromNode(node, isDirectory);
            if (node is FileNode.FileEntry entry)
            {
                FileDesc = GetMemoryViewAccessor(entry);
            }
            return STATUS_SUCCESS;
        }

        public override int Read(object FileNode, object FileDesc, nint Buffer, ulong Offset, uint Length, out uint BytesTransferred)
        {
            BytesTransferred = 0;
            if (FileNode is not FileNode.FileEntry entry || FileDesc is not MemoryMappedViewAccessor accessor)
            {
                return STATUS_OBJECT_TYPE_MISMATCH;
            }
            if (Offset >= (ulong)entry.FileSize)
            {
                return STATUS_SUCCESS;
            }
            var count = (uint)Math.Min((ulong)entry.FileSize - Offset, Length);
            unsafe
            {
                byte* basePtr = null;
                try
                {
                    accessor.SafeMemoryMappedViewHandle.AcquirePointer(ref basePtr);
                    System.Buffer.MemoryCopy(basePtr + accessor.PointerOffset + Offset, (void*)Buffer, count, count);
                    BytesTransferred = count;
                }
                finally
                {
                    if (basePtr != null)
                    {
                        accessor.SafeMemoryMappedViewHandle.ReleasePointer();
                    }
                }
            }
            return STATUS_SUCCESS;
        }

        public override void Close(object FileNode, object FileDesc)
        {
            if (FileDesc != null && FileDesc is MemoryMappedViewAccessor accessor)
            {
                accessor.Dispose();
            }
        }

        public override int GetFileInfo(object FileNode, object FileDesc, out Fsp.Interop.FileInfo FileInfo)
        {
            FileInfo = default;
            if (FileNode == null)
            {
                return STATUS_DATA_ERROR;
            }
            FileInfo = GetFileInfoFromNode((FileNode)FileNode, FileNode is FileNode.DirectoryView);
            return STATUS_SUCCESS;
        }

        public override int GetSecurity(object FileNode, object FileDesc, ref byte[] SecurityDescriptor)
        {
            if (FileNode == null)
            {
                return STATUS_DATA_ERROR;
            }
            SecurityDescriptor = FileNode is FileNode.FileEntry ? SecurityUtils.ReadOnlyFileDescriptor : SecurityUtils.ReadOnlyDirectoryDescriptor;
            return STATUS_SUCCESS;
        }

        public override bool ReadDirectoryEntry(
            object FileNode, object FileDesc, 
            string Pattern, string Marker, ref object Context, 
            out string FileName, out Fsp.Interop.FileInfo FileInfo)
        {
            FileName = default!;
            FileInfo = default;
            if (FileNode == null || FileNode is not FileNode.DirectoryView dirView)
            {
                return false;
            }
            if (Context == null)
            {
                Pattern ??= "*";
                int fileNameIndex = 0;
                if (Marker != null)
                {
                    fileNameIndex = Array.BinarySearch(dirView.EntryNames, Marker, StringComparer.Ordinal.WithNaturalSort());
                    if (fileNameIndex >= 0)
                    {
                        ++fileNameIndex;
                    }
                    else
                    {
                        fileNameIndex = ~fileNameIndex;
                    }
                }
                var iter =
                    from index in Enumerable.Range(fileNameIndex, dirView.EntryNames.Length - fileNameIndex)
                    where dirView.DirectoryFlags[index] || FileSystemName.MatchesWin32Expression(Pattern, dirView.EntryNames[index], false)
                    select index;
                Context = iter.GetEnumerator();
            }
            if (Context is not IEnumerator<int> indexIter)
            {
                return false;
            }
            if (indexIter.MoveNext())
            {
                var index = indexIter.Current;
                FileName = dirView.EntryNames[index];
                var isDirecory = dirView.DirectoryFlags[index];
                FileNode node = isDirecory ? dirView.Dirs[FileName] : dirView.Files[FileName];
                FileInfo = GetFileInfoFromNode(node, isDirecory);
                return true;
            }
            return false;
        }

        public override void Unmounted(object Host)
        {
            foreach (var mmfMap in hostFileMap.Values)
            {
                foreach (var mmf in mmfMap.Values)
                {
                    mmf.Dispose();
                }
            }
        }
    }
}
