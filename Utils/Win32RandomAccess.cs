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

        private const int ERROR_IO_PENDING = 997;

        // dwFlagsAndAttributes = FILE_ATTRIBUTE_NORMAL | FILE_FLAG_OVERLAPPED;
        // FileOptions.Asynchronous equals FILE_FLAG_OVERLAPPED (0x40000000).
        private const uint OpenFlagsAndAttributes = (uint)FileAttributes.Normal | (uint)FileOptions.Asynchronous;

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
            uint dwFlagsAndAttributes,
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

        [DllImport(
            "kernel32.dll",
            EntryPoint = "GetOverlappedResult",
            ExactSpelling = true,
            SetLastError = true,
            CallingConvention = CallingConvention.Winapi)]
        private static unsafe extern bool GetOverlappedResult(
            SafeFileHandle hFile,
            NativeOverlapped* lpOverlapped,
            out uint lpNumberOfBytesTransferred,
            bool bWait);

        /// <summary>
        /// Opens the backing physical file for read-only access. The handle is created with
        /// FILE_FLAG_OVERLAPPED, which is required for concurrent random reads on the same handle
        /// (Read always specifies the offset via OVERLAPPED and never relies on the shared file pointer).
        /// </summary>
        public static SafeFileHandle OpenFileReadOnly(string path)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            var handle = CreateFileW(
                path,
                GENERIC_READ,
                FileShare.Read | FileShare.Write | FileShare.Delete,
                IntPtr.Zero,
                FileMode.Open,
                OpenFlagsAndAttributes,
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
            // The handle is opened with FILE_FLAG_OVERLAPPED, so ReadFile reports an incomplete
            // read as ERROR_IO_PENDING instead of blocking. A per-call event is attached to the
            // OVERLAPPED so that concurrent reads on the same handle each wait on their own
            // completion (an OVERLAPPED with a NULL event would share the file handle's signaled
            // state, which cannot distinguish between simultaneous operations).
            using var completedEvent = new ManualResetEvent(initialState: false);
            NativeOverlapped overlapped = default;
            overlapped.OffsetLow = (int)(offset & 0xFFFFFFFF);
            overlapped.OffsetHigh = (int)(offset >> 32);
            overlapped.EventHandle = completedEvent.SafeWaitHandle.DangerousGetHandle();

            uint bytesRead;
            unsafe
            {
                if (ReadFile(fileHandle, (byte*)buffer.ToPointer(), length, out bytesRead, &overlapped))
                {
                    return bytesRead;
                }
            }

            var error = Marshal.GetLastWin32Error();
            if (error != ERROR_IO_PENDING)
            {
                throw new Win32Exception(error);
            }

            // The read is still in flight: wait for it to complete (the OS signals the event) and
            // then fetch the transfer count. Previously ERROR_IO_PENDING was thrown and mapped to
            // STATUS_PENDING, which WinFsp treats as an asynchronous operation that the file system
            // must complete later; it was never completed, so the caller waited forever.
            completedEvent.WaitOne();
            unsafe
            {
                if (!GetOverlappedResult(fileHandle, &overlapped, out bytesRead, bWait: false))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                }
            }
            return bytesRead;
        }
    }
}
