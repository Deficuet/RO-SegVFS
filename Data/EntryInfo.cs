using System;

namespace ROVFS.Data
{
    /// <summary>
    /// A single directory entry produced by enumeration: its key and node type.
    /// </summary>
    /// <typeparam name="TEntryKey">
    /// Entry key type; the key is handed back to DirectoryViewBase.GetEntryName to obtain the
    /// display name.
    /// </typeparam>
    public readonly struct EntryInfo<TEntryKey>
        where TEntryKey : notnull, IEquatable<TEntryKey>
    {
        public EntryInfo(TEntryKey entryKey, bool isDirectory)
        {
            EntryKey = entryKey;
            IsDirectory = isDirectory;
        }

        /// <summary>The entry key, resolved to a display name via GetEntryName.</summary>
        public TEntryKey EntryKey { get; }

        /// <summary>Whether the entry is a directory.</summary>
        public bool IsDirectory { get; }

        public void Deconstruct(out TEntryKey entryKey, out bool isDirectory)
        {
            entryKey = EntryKey;
            isDirectory = IsDirectory;
        }
    }
}
