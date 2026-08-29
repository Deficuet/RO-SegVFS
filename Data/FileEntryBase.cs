using System;
using System.Collections.Generic;
using System.Text;

namespace ROVFS.Data
{
    public abstract class FileEntryBase : FileSystemNode
    {
        protected FileEntryBase(ulong indexNumber) : base(indexNumber)
        {
        }

        public abstract ulong GetFileSize();
        public abstract ulong GetFileOffset();
    }
}
