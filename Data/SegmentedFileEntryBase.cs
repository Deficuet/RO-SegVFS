namespace ROVFS.Data
{
    public abstract class SegmentedFileEntryBase : FileSystemNode
    {
        protected SegmentedFileEntryBase(ulong indexNumber) : base(indexNumber)
        {
        }

        public abstract ulong GetFileOffset();
        public abstract ulong GetFileSize();
    }
}
