using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ROSegVFS.Data
{
    public class FileSystemManager
    {
        public string HostFileRoot;
        public ulong GlobalTimestamp;
        public Dictionary<string, ulong> PackageTimestampMap;
        public ulong TotalSize;
        public ulong IndexNumber;
        public FileNode.DirectoryView RootDirectoryView;

        public FileSystemManager(string streamingAssetsResRoot)
        {
            HostFileRoot = streamingAssetsResRoot;
            PackageTimestampMap = new();
            RootDirectoryView = new(IndexNumber++);
            TotalSize = 0;
            IndexNumber = 0;
        }

        private bool TryResolveParent(string path, out FileNode.DirectoryView parentView, out string baseName)
        {
            parentView = null;
            baseName = null;
            var dir = Path.GetDirectoryName(path);
            if (dir == null)
            {
                parentView = RootDirectoryView;
                return true;
            }
            baseName = Path.GetFileName(path);
            var dirIt = dir.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries
            ).GetEnumerator();
            var dirView = RootDirectoryView;
            while (dirIt.MoveNext())
            {
                var dirName = (string)dirIt.Current;
                if (!dirView.Dirs.TryGetValue(dirName, out dirView))
                {
                    return false;
                }
            }
            parentView = dirView;
            return true;
        }

        public bool TryResolveNode(string path, out FileNode node, out bool isDirectory)
        {
            node = null;
            isDirectory = false;
            if (!TryResolveParent(path, out var parentView, out var baseName))
            {
                return false;
            }
            if (baseName == null)
            {
                node = parentView;
                isDirectory = true;
                return true;
            }
            if (parentView.Dirs.TryGetValue(baseName, out var dirView))
            {
                node = dirView;
                isDirectory = true;
                return true;
            }
            if (parentView.Files.TryGetValue(baseName, out var fileEntry))
            {
                node = fileEntry;
                isDirectory = false;
                return true;
            }
            return false;
        }

        public FileNode.FileEntry CreateFileEntry()
        {
            return new(IndexNumber++);
        }

        public void AddFile(string filePath, FileNode.FileEntry entry)
        {
            var dir = Path.GetDirectoryName(filePath);
            var fileName = Path.GetFileName(filePath);
            var dirIt = dir.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, 
                StringSplitOptions.RemoveEmptyEntries
            ).GetEnumerator();
            var dirView = RootDirectoryView;
            while (dirIt.MoveNext())
            {
                var dirName = (string)dirIt.Current;
                if (!dirView.Dirs.TryGetValue(dirName, out var nextDirView))
                {
                    nextDirView = new(IndexNumber++);
                    dirView.Dirs[dirName] = nextDirView;
                }
                dirView = nextDirView;
            }
            dirView.Files[fileName] = entry;
        }

        public void FinishConstruct(ulong totalSize)
        {
            this.TotalSize = totalSize;
            GlobalTimestamp = PackageTimestampMap.Values.Min();
            RootDirectoryView.Finish();
        }
    }
}
