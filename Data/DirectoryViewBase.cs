using System;
using System.Collections.Generic;

namespace ROVFS.Data
{
    public abstract class DirectoryViewBase<TFileEntry, TDirectoryView, TEntryKey> : FileSystemNode
        where TFileEntry : notnull, FileSystemNode
        where TDirectoryView : notnull, DirectoryViewBase<TFileEntry, TDirectoryView, TEntryKey>
        where TEntryKey : notnull, IEquatable<TEntryKey>
    {
        /// <summary>
        /// Enumerates the direct children of the current directory.
        /// A directory view only knows its children's names and whether each child is a file or a
        /// subdirectory; it does not know sizes or timestamps. FileInfo is obtained by
        /// ReadOnlyFileSystem resolving each entry by its full path (flat dictionary lookup).
        /// </summary>
        /// <param name="marker">The last entry name returned by the previous enumeration, used to resume
        /// enumeration; null means starting from the beginning.</param>
        /// <param name="pattern">The directory enumeration wildcard; non-null only when
        /// host.PassQueryDirectoryPattern is true.</param>
        public abstract IEnumerable<(TEntryKey entryKey, bool isDirectory)> GetEntryInfoEnumerable(string? marker, string pattern);

        public abstract string GetEntryName(TEntryKey entryKey);
    }
}
