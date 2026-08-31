using System;
using System.Collections.Generic;

namespace ROVFS.Data
{
    public abstract class DirectoryViewBase<TFileEntry, TDirectoryView, TEntryKey> : FileSystemNode
        where TFileEntry : notnull, FileSystemNode
        where TDirectoryView : notnull, DirectoryViewBase<TFileEntry, TDirectoryView, TEntryKey>
        where TEntryKey : notnull, IEquatable<TEntryKey>
    {
        public DirectoryViewBase(ulong indexNumber) : base(indexNumber)
        {
        }

        public abstract IEnumerable<(TEntryKey entryKey, bool isDirectory)> GetEntryInfoEnumerable(string? marker, string pattern);
        public abstract string GetEntryName(TEntryKey entryKey);
        public abstract TFileEntry GetFileEntry(TEntryKey entryKey);
        public abstract TDirectoryView GetSubDirectoryView(TEntryKey entryKey);
    }
}
