using System.Runtime.InteropServices;

namespace CpuIsolation.Core;

public static class InteropMethods
{
    [DllImport("kernel32.dll")]
    public static extern uint GetLastError();

    [DllImport("kernel32.dll")]
    public static extern IntPtr GetCurrentThread();

    [DllImport("kernel32.dll")]
    public static extern UIntPtr SetThreadAffinityMask(IntPtr hThread, UIntPtr dwThreadAffinityMask);

    public enum THREADINFOCLASS : int
    {
        ThreadBasicInformation = 0,
        ThreadQuerySetWin32StartAddress = 9
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct THREAD_BASIC_INFORMATION
    {
        public uint ExitStatus;
        public IntPtr TebBaseAddress;
        public CLIENT_ID ClientId;
        public UIntPtr AffinityMask;
        public int Priority;
        public int BasePriority;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CLIENT_ID
    {
        public IntPtr UniqueProcess;
        public IntPtr UniqueThread;
    }

    [DllImport("ntdll.dll")]
    public static extern int NtQueryInformationThread(
        IntPtr ThreadHandle,
        THREADINFOCLASS ThreadInformationClass,
        ref THREAD_BASIC_INFORMATION ThreadInformation,
        uint ThreadInformationLength,
        out uint ReturnLength);
}