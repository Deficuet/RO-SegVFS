namespace ROVFS.Data
{
    public abstract class FileSystemNode
    {
        public ulong IndexNumber;

        protected FileSystemNode(ulong indexNumber)
        {
            IndexNumber = indexNumber;
        }
    }
}
