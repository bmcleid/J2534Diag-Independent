using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace J2534Diag
{
    // Child cannot receive permission until its kill-on-parent-exit job is set.
    internal sealed class GmModuleWorkerJob:IDisposable
    {
        private IntPtr _handle;
        [StructLayout(LayoutKind.Sequential)]private struct BasicLimits {public long ProcessTime,JobTime;public uint Flags;public UIntPtr MinWorking,MaxWorking;public uint Active;public UIntPtr Affinity;public uint Priority,Scheduling;}
        [StructLayout(LayoutKind.Sequential)]private struct IoCounters {public ulong ReadOps,WriteOps,OtherOps,ReadBytes,WriteBytes,OtherBytes;}
        [StructLayout(LayoutKind.Sequential)]private struct ExtendedLimits {public BasicLimits Basic;public IoCounters Io;public UIntPtr ProcessMemory,JobMemory,PeakProcessMemory,PeakJobMemory;}
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]private static extern IntPtr CreateJobObject(IntPtr attributes,string name);
        [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool SetInformationJobObject(IntPtr job,int kind,ref ExtendedLimits value,uint size);
        [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
        [DllImport("kernel32.dll")][return:MarshalAs(UnmanagedType.Bool)]private static extern bool CloseHandle(IntPtr handle);
        public static GmModuleWorkerJob Attach(Process process)
        {
            if(Environment.OSVersion.Platform!=PlatformID.Win32NT)throw new PlatformNotSupportedException("Worker containment requires Windows Job Object.");
            var result=new GmModuleWorkerJob {_handle=CreateJobObject(IntPtr.Zero,null)};
            if(result._handle==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
            var limits=new ExtendedLimits {Basic=new BasicLimits {Flags=0x2000}};
            if(!SetInformationJobObject(result._handle,9,ref limits,(uint)Marshal.SizeOf(typeof(ExtendedLimits))) || !AssignProcessToJobObject(result._handle,process.Handle)) {
                int error=Marshal.GetLastWin32Error();result.Dispose();throw new Win32Exception(error);
            }
            return result;
        }
        public void Dispose() {if(_handle!=IntPtr.Zero){if(!CloseHandle(_handle))throw new InvalidOperationException("Cannot close worker Job Object.");_handle=IntPtr.Zero;}}
    }
}
