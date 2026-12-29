using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace MemoryAccess.Core;

/// <summary>
/// Finds the files that another program has open.
/// </summary>
public static class OpenFiles
{
    private const int HANDLES_OF_PROCESS = 51;
    private const int BUFFER_IS_TOO_SMALL = unchecked((int)0xC0000004);
    private const int FIRST_BUFFER_SIZE = 0x10000;
    // More handles can be opened between two tries.
    private const int EXTRA_BUFFER_SIZE = 0x1000;

    private const int SAME_ACCESS = 2;
    private const int IS_ON_DISK = 1;
    private const int MAXIMUM_PATH_LENGTH = 1024;

    private const string PATH_PREFIX = @"\\?\";
    private const string NETWORK_PATH_PREFIX = @"\\?\UNC\";

    /// <returns>The paths. Empty when Windows does not give them.</returns>
    public static List<string> Find(SafeProcessHandle process)
    {
        List<string> paths = [];

        foreach (IntPtr handle in ReadHandles(process))
        {
            if (!DuplicateHandle(process, handle, GetCurrentProcess(), out SafeFileHandle file, 0, false, SAME_ACCESS))
            {
                continue;
            }

            using (file)
            {
                char[] path = new char[MAXIMUM_PATH_LENGTH];

                if (GetFileType(file) == IS_ON_DISK && GetFinalPathNameByHandle(file, path, path.Length, 0) is > 0 and < MAXIMUM_PATH_LENGTH and var length)
                {
                    paths.Add(RemovePrefix(new string(path, 0, length)));
                }
            }
        }

        return paths;
    }

    private static List<IntPtr> ReadHandles(SafeProcessHandle process)
    {
        int size = FIRST_BUFFER_SIZE;

        while (true)
        {
            byte[] buffer = new byte[size];
            int status = NtQueryInformationProcess(process, HANDLES_OF_PROCESS, buffer, size, out int neededSize);

            if (status == BUFFER_IS_TOO_SMALL)
            {
                size = neededSize + EXTRA_BUFFER_SIZE;
                continue;
            }

            // The number of handles and an empty number come before the first one.
            return status != 0
                ? []
                : MemoryMarshal.Cast<byte, HandleEntry>(buffer.AsSpan(2 * IntPtr.Size))[..(int)MemoryMarshal.Read<IntPtr>(buffer)].ToArray().Select(entry => entry.Handle).ToList();
        }
    }

    private static string RemovePrefix(string path)
    {
        if (path.StartsWith(NETWORK_PATH_PREFIX))
        {
            return @"\\" + path[NETWORK_PATH_PREFIX.Length..];
        }

        return path.StartsWith(PATH_PREFIX) ? path[PATH_PREFIX.Length..] : path;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct HandleEntry
    {
        public IntPtr Handle;
        public IntPtr HandleCount;
        public IntPtr PointerCount;
        public int Access;
        public int ObjectType;
        public int Attributes;
        public int Reserved;
    }

    [DllImport("ntdll.dll")]
    private static extern int NtQueryInformationProcess(SafeProcessHandle process, int informationClass, [Out] byte[] information, int length, out int neededLength);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DuplicateHandle(SafeProcessHandle sourceProcess, IntPtr sourceHandle, IntPtr targetProcess, out SafeFileHandle targetHandle, int access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int options);

    [DllImport("kernel32.dll")]
    private static extern int GetFileType(SafeFileHandle file);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetFinalPathNameByHandleW")]
    private static extern int GetFinalPathNameByHandle(SafeFileHandle file, [Out] char[] path, int length, int flags);
}