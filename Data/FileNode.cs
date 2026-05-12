using NaturalSort.Extension;
using System;
using System.Collections.Generic;

namespace ROSegVFS.Data
{
    public abstract class FileNode
    {
        public ulong IndexNumber;

        protected FileNode(ulong indexNumber)
        {
            IndexNumber = indexNumber;
        }

        public class FileEntry : FileNode
        {
            public string PackageName;
            public string ResName;
            public string BundleName;
            public long FileOffset;
            public long FileSize;

            public FileEntry(ulong indexNumber) : base(indexNumber)
            {
            }
        }

        public class DirectoryView : FileNode
        {
            public long DirCount;
            public long FileCount;
            public Dictionary<string, DirectoryView> Dirs;
            public Dictionary<string, FileEntry> Files;
            public string[] EntryNames;
            public bool[] DirectoryFlags;

            public DirectoryView(ulong indexNumber) : base(indexNumber)
            {
                Dirs = new();
                Files = new();
            }

            public void Finish()
            {
                foreach (var dirView in Dirs.Values)
                {
                    dirView.Finish();
                }
                DirCount = Dirs.Count;
                FileCount = Files.Count;
                EntryNames = new string[DirCount + FileCount];
                DirectoryFlags = new bool[DirCount + FileCount];
                ulong i = 0;
                foreach (var dirName in Dirs.Keys)
                {
                    EntryNames[i] = dirName;
                    DirectoryFlags[i] = true;
                    ++i;
                }
                foreach (var fileName in Files.Keys)
                {
                    EntryNames[i] = fileName;
                    DirectoryFlags[i] = false;
                    ++i;
                }
                Array.Sort(EntryNames, DirectoryFlags, StringComparer.Ordinal.WithNaturalSort());
            }
        }
    }
}
