using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;

namespace J2534Diag
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct ModuleNativeMessage
    {
        public uint ProtocolID,RxStatus,TxFlags,Timestamp,DataSize,ExtraDataIndex;
        [MarshalAs(UnmanagedType.ByValArray,SizeConst=4128)]public byte[] Data;
    }

    // This qualification binding intentionally accepts only the named compiled
    // fake DLL with pinned bytes AND its private identity export. Not a physical
    // provider selector. A later registered physical binding needs separate review.
    public sealed class NativeGmModuleFixtureApi:INativeGmModuleApi
    {
        private IntPtr _library;private FileStream _file;private readonly GmModuleRoute _route;
        private bool _openState,_channelState,_filterState,_spent;private uint _device,_channel;
        private readonly List<string> _trace=new List<string>();
        private static readonly List<NativeGmModuleFixtureApi> FailedLoads=new List<NativeGmModuleFixtureApi>();
        public IEnumerable<string> NativeTrace {get {return _trace.ToArray();}}
        public int NativeWriteEntries {get;private set;}
        public uint LastReadCount {get;private set;}
        [DllImport("kernel32.dll",EntryPoint="LoadLibraryExW",CharSet=CharSet.Unicode,SetLastError=true)]
        private static extern IntPtr LoadLibraryEx(string path,IntPtr reserved,uint flags);
        [DllImport("kernel32.dll",CharSet=CharSet.Ansi,SetLastError=true)]private static extern IntPtr GetProcAddress(IntPtr library,string name);
        [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]private static extern bool FreeLibrary(IntPtr library);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint Identity();
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint OpenCall(IntPtr name,out uint device);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint CloseCall(uint device);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint ConnectCall(uint device,uint protocol,uint flags,uint baud,out uint channel);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint DisconnectCall(uint channel);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint FilterCall(uint channel,uint type,ref ModuleNativeMessage mask,ref ModuleNativeMessage pattern,IntPtr flow,out uint filter);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint StopCall(uint channel,uint filter);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint WriteCall(uint channel,ref ModuleNativeMessage frame,ref uint count,uint timeout);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]private delegate uint ReadCall(uint channel,[In,Out]ModuleNativeMessage[] frames,ref uint count,uint timeout);
        private OpenCall _open;private CloseCall _close;private ConnectCall _connect;private DisconnectCall _disconnect;
        private FilterCall _filter;private StopCall _stop;private WriteCall _write;private ReadCall _read;

        public NativeGmModuleFixtureApi(string path,string expectedSha256,GmModuleRoute route)
        {
            if(Environment.OSVersion.Platform!=PlatformID.Win32NT || !Environment.Is64BitProcess)
                throw new PlatformNotSupportedException("Requires isolated x64 Windows fake-driver qualification.");
            if(route==null || !GmModuleRoute.Reviewed.Contains(route))throw new ArgumentException("Reviewed route required.");
            _route=route;
            if(string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) ||
                !string.Equals(Path.GetFileName(path),"mock-gm-module.dll",StringComparison.OrdinalIgnoreCase) ||
                expectedSha256==null || expectedSha256.Length!=64 || !expectedSha256.All(Uri.IsHexDigit))
                throw new InvalidOperationException("Only fingerprinted mock-gm-module.dll is permitted here.");
            try {
                _file=new FileStream(Path.GetFullPath(path),FileMode.Open,FileAccess.Read,FileShare.Read);
                string actual;using(var sha=SHA256.Create())actual=BitConverter.ToString(sha.ComputeHash(_file)).Replace("-","");
                if(!actual.Equals(expectedSha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Fake DLL bytes changed.");
                _library=LoadLibraryEx(Path.GetFullPath(path),IntPtr.Zero,0x900); // DLL directory and System32 only.
                if(_library==IntPtr.Zero)throw new Win32Exception(Marshal.GetLastWin32Error());
                if(Resolve<Identity>("ModuleFixtureIdentity")()!=0x4D4F444C)throw new InvalidDataException("Not the module qualification fixture.");
                _open=Resolve<OpenCall>("PassThruOpen");_close=Resolve<CloseCall>("PassThruClose");
                _connect=Resolve<ConnectCall>("PassThruConnect");_disconnect=Resolve<DisconnectCall>("PassThruDisconnect");
                _filter=Resolve<FilterCall>("PassThruStartMsgFilter");_stop=Resolve<StopCall>("PassThruStopMsgFilter");
                _write=Resolve<WriteCall>("PassThruWriteMsgs");_read=Resolve<ReadCall>("PassThruReadMsgs");
            } catch {
                if(_library!=IntPtr.Zero && !FreeLibrary(_library)) {lock(FailedLoads)FailedLoads.Add(this);throw;}
                _library=IntPtr.Zero;if(_file!=null){_file.Dispose();_file=null;}throw;
            }
        }
        private T Resolve<T>(string name) where T:class
        {IntPtr address=GetProcAddress(_library,name);if(address==IntPtr.Zero)throw new EntryPointNotFoundException(name);return (T)(object)Marshal.GetDelegateForFunctionPointer(address,typeof(T));}
        private void Loaded() {if(_library==IntPtr.Zero)throw new ObjectDisposedException("NativeGmModuleFixtureApi");}
        private void Channel(uint channel) {Loaded();if(!_channelState || channel!=_channel)throw new InvalidOperationException("Channel is not owned.");}
        private void Trace(string value) {if(_trace.Count>=512)throw new InvalidDataException("Native trace capacity exceeded.");_trace.Add(value);}
        private static ModuleNativeMessage Message(byte[] data)
        {var m=new ModuleNativeMessage {ProtocolID=5,DataSize=(uint)data.Length,Data=new byte[4128]};Array.Copy(data,m.Data,data.Length);return m;}
        public uint Open(out uint device)
        {Loaded();if(_openState)throw new InvalidOperationException("Already opened.");uint s=_open(IntPtr.Zero,out device);if(s==0){_device=device;_openState=true;}Trace("NativeOpen="+s);return s;}
        public uint ConnectCan500k(uint device,out uint channel)
        {Loaded();if(!_openState || device!=_device || _channelState)throw new InvalidOperationException("Device is not exclusively owned.");uint s=_connect(device,5,0,500000,out channel);if(s==0){_channel=channel;_channelState=true;}Trace("NativeConnect="+s);return s;}
        public uint StartExactFilter(uint channel,uint responder,out uint filter)
        {
            Channel(channel);if(_filterState || responder!=_route.ResponseId)throw new InvalidOperationException("Only reviewed responder filter permitted.");
            var mask=Message(new byte[]{255,255,255,255});var pattern=Message(new byte[]{0,0,(byte)(responder>>8),(byte)responder});
            uint s=_filter(channel,1,ref mask,ref pattern,IntPtr.Zero,out filter);if(s==0)_filterState=true;Trace("NativeFilter="+s);return s;
        }
        public void WriteExact(uint channel,byte[] frame,Func<bool> permission,CancellationToken cancellation)
        {
            Channel(channel);if(!_filterState || _spent)throw new InvalidOperationException("Requires filtered channel and unused one-request budget.");
            byte[] exact=frame==null?null:(byte[])frame.Clone();_route.RequireRequest(exact);
            var m=Message(exact);uint count=1;
            if(permission==null)throw new InvalidOperationException("No scoped permission.");
            NativeGmModuleSession.RequirePermission(permission,cancellation);
            _spent=true;NativeWriteEntries++; // Counts every delegate entry, including rejected native writes.
            uint s=_write(channel,ref m,ref count,100);
            Trace("NativeWrite status="+s+" count="+count+" frame="+BitConverter.ToString(exact).Replace("-",""));
            if(s!=0 || count!=1)throw new InvalidDataException("Native write did not confirm exactly one request; no retry.");
        }
        public IList<GmModuleFrame> ReadFrames(uint channel,int maximum,int timeoutMilliseconds)
        {
            Channel(channel);if(!_filterState || maximum<1 || maximum>16 || timeoutMilliseconds<0 || timeoutMilliseconds>100)
                throw new InvalidOperationException("Read outside reviewed bounds.");
            var buffer=new ModuleNativeMessage[maximum];for(int i=0;i<maximum;i++)buffer[i]=Message(new byte[0]);
            uint count=(uint)maximum;uint status=_read(channel,buffer,ref count,(uint)timeoutMilliseconds);
            LastReadCount=count;
            Trace("NativeRead status="+status+" count="+count+" timeout="+timeoutMilliseconds);
            if(count>(uint)maximum)throw new InvalidDataException("Native count exceeds allocated slots.");
            if(status!=0 && !((status==9 || status==0x10) && count==0)) {
                for(int i=0;i<count;i++) {
                    var rejected=buffer[i];
                    Trace("RejectedNativeRX size="+rejected.DataSize+" raw="+BitConverter.ToString(rejected.Data.Take((int)Math.Min(rejected.DataSize,4128u)).ToArray()).Replace("-",""));
                }
                throw new InvalidDataException("Native read status/count unqualified: "+status+"/"+count);
            }
            var frames=new List<GmModuleFrame>();
            for(int i=0;i<count;i++) {
                var m=buffer[i];
                if(m.DataSize>4128 || m.Data==null || m.Data.Length<m.DataSize)throw new InvalidDataException("Native data size invalid.");
                byte[] raw=m.Data.Take((int)m.DataSize).ToArray();
                Trace("NativeRX protocol="+m.ProtocolID+" flags="+m.RxStatus+" tx="+m.TxFlags+" extra="+m.ExtraDataIndex+" raw="+BitConverter.ToString(raw).Replace("-",""));
                if(m.ProtocolID!=5 || m.TxFlags!=0 || m.ExtraDataIndex!=0 && m.ExtraDataIndex!=m.DataSize)
                    throw new InvalidDataException("Native receive metadata unqualified.");
                if(m.RxStatus==1)continue; // TX indication is evidence, never a value.
                if(m.RxStatus!=0 || m.DataSize<5 || m.DataSize>12)throw new InvalidDataException("Native frame is malformed or not a complete standard-CAN RX.");
                frames.Add(new GmModuleFrame {Data=raw,RxStatus=0});
            }
            return frames;
        }
        public uint StopFilter(uint channel,uint filter)
        {Channel(channel);uint s=_stop(channel,filter);if(s==0)_filterState=false;Trace("NativeStopFilter="+s);return s;}
        public uint Disconnect(uint channel)
        {Channel(channel);uint s=_disconnect(channel);if(s==0){_channelState=false;_filterState=false;}Trace("NativeDisconnect="+s);return s;}
        public uint Close(uint device)
        {Loaded();if(!_openState || device!=_device)throw new InvalidOperationException("No owned device.");uint s=_close(device);if(s==0)_openState=false;Trace("NativeClose="+s);return s;}
        public void Dispose()
        {
            if(_library==IntPtr.Zero)return;
            if(_openState || _channelState || _filterState)throw new InvalidOperationException("Live/uncertain native resources prevent unload.");
            if(!FreeLibrary(_library))throw new Win32Exception(Marshal.GetLastWin32Error());
            _library=IntPtr.Zero;_file.Dispose();_file=null;Trace("NativeUnload=Succeeded");
        }
    }
}
