namespace ROVFS.Data
{
    public abstract class DirectoryViewBase<TFileEntry, TDirectoryView> : FileSystemNode
        where TFileEntry : FileSystemNode
        where TDirectoryView : DirectoryViewBase<TFileEntry, TDirectoryView>
    {
        public DirectoryViewBase(ulong indexNumber) : base(indexNumber)
        {
        }

        public abstract (string entryName, bool isDirectory) GetEntryInfo(int entryIndex);
        public abstract int GetEntryNameIndex(string entryName);
        public abstract int GetEntryCount();
        public abstract bool CheckEntryMatch(int entryIndex, string pattern);
        public abstract TFileEntry GetFileEntry(string entryName);
        public abstract TDirectoryView GetSubDirectoryView(string entryName);
    }
}
