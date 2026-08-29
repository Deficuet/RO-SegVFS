using Microsoft.Win32.SafeHandles;
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace ROVFS.Utils
{
    public static class Win32RandomAccess
    {
        private const uint GENERIC_READ = 0x80000000;

        [DllImport(
            "kernel32.dll",
            EntryPoint = "CreateFileW",
            ExactSpelling = true,
            SetLastError = true,
            CallingConvention = CallingConvention.Winapi,
            CharSet = CharSet.Unicode)]
        private static extern SafeFileHandle CreateFileW(
            string lpFileName,
            uint dwDesiredAccess,
            FileShare dwShareMode,
            IntPtr lpSecurityAttributes,
            FileMode dwCreationDisposition,
            FileAttributes dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        [DllImport(
            "kernel32.dll",
            EntryPoint = "ReadFile",
            ExactSpelling = true,
            SetLastError = true,
            CallingConvention = CallingConvention.Winapi)]
        private static unsafe extern bool ReadFile(
            SafeFileHandle hFile,
            byte* lpBuffer,
            uint nNumberOfBytesToRead,
            out uint lpNumberOfBytesRead,
            NativeOverlapped* lpOverlapped);

        public static SafeFileHandle OpenFileReadOnly(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            var handle = CreateFileW(
                path,
                GENERIC_READ,
                FileShare.Read | FileShare.Write | FileShare.Delete,
                IntPtr.Zero,
                FileMode.Open,
                FileAttributes.Normal,
                IntPtr.Zero);
            if (handle.IsInvalid)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            return handle;
        }

        public static uint Read(SafeFileHandle fileHandle, IntPtr buffer, uint length, ulong offset)
        {
            if (fileHandle == null)
            {
                throw new ArgumentNullException(nameof(fileHandle));
            }
            if (fileHandle.IsClosed)
            {
                throw new ObjectDisposedException(nameof(fileHandle));
            }
            if (buffer == IntPtr.Zero)
            {
                throw new ArgumentNullException(nameof(buffer));
            }
            uint bytesRead;
            unsafe
            {
                NativeOverlapped overlapped = default!;
                overlapped.OffsetLow = (int)(offset & 0xFFFFFFFF);
                overlapped.OffsetHigh = (int)(offset >> 32);
                if (!ReadFile(fileHandle, (byte*)buffer.ToPointer(), length, out bytesRead, &overlapped))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
            }
            return bytesRead;
        }
    }
}
