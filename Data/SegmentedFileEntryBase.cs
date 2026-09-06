namespace ROVFS.Data
{
    public abstract class SegmentedFileEntryBase : FileSystemNode
    {
        /// <summary>
        /// The base offset of this segment within the backing physical file
        /// (the physical offset that virtual file offset 0 maps to).
        /// </summary>
        public abstract ulong BackingFileOffset { get; }

        /// <summary>
        /// The virtual file size presented by this segment.
        /// </summary>
        public abstract ulong FileSize { get; }
    }
}
