using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;

namespace J2534Diag
{
    // Separate from the immutable receive-only native capture API.
    public interface INativeGmModuleApi : IDisposable
    {
        uint Open(out uint device);
        uint ConnectCan500k(uint device,out uint channel);
        uint StartExactFilter(uint channel,uint responder,out uint filter);
        void WriteExact(uint channel,byte[] frame,Func<bool> permission,CancellationToken cancellation);
        IList<GmModuleFrame> ReadFrames(uint channel,int maximum,int timeoutMilliseconds);
        uint StopFilter(uint channel,uint filter);
        uint Disconnect(uint channel);
        uint Close(uint device);
        IEnumerable<string> NativeTrace {get;}
        uint LastReadCount {get;}
    }

    public sealed class NativeGmModuleReport
    {
        public GmModuleResult Result {get;internal set;}
        public string ReadOutcome {get;internal set;}
        public string CleanupOutcome {get;internal set;}
        public bool Quarantined {get;internal set;}
        public ReadOnlyCollection<string> Events {get;internal set;}
    }

    // Qualification runner only. No GUI/CLI creates a physical provider.
    // A failure to prove acquisition/cleanup retains the process-wide lease.
    public sealed class NativeGmModuleSession
    {
        private INativeGmModuleApi _retainedApi;
        private int _used;
        public NativeGmModuleReport Run(GmModuleRoute route,Func<INativeGmModuleApi> factory,
            Func<bool> permission,CancellationToken cancellation,Action<string> observer=null)
        {
            if(route==null || !GmModuleRoute.Reviewed.Contains(route) || factory==null || permission==null)
                throw new ArgumentException("Require an exact reviewed module and scoped callbacks.");
            if(Interlocked.Exchange(ref _used,1)!=0)throw new InvalidOperationException("Session is one-shot.");
            var events=new Journal(observer);
            Func<bool> scopedPermission=()=>permission() && !events.ObserverFailed;
            var result=new GmModuleReply(route).Snapshot("NotStarted");
            bool lease=false,opened=false,connected=false,filtered=false,uncertain=false,failedCleanup=false;
            bool callPending=false;uint device=0,channel=0,filter=0;
            string cleanup="NotOpened";
            try {
                RequirePermission(scopedPermission,cancellation);
                if(!J2534ConnectionOwnership.TryAcquire(this,"GM module qualification"))
                    throw new InvalidOperationException("Another connection owns J2534; no factory called.");
                lease=true;
                RequirePermission(scopedPermission,cancellation);
                events.Add("Factory ENTER");RequirePermission(scopedPermission,cancellation);callPending=true;
                _retainedApi=factory();
                if(_retainedApi==null)throw new InvalidOperationException("Factory returned no API.");
                callPending=false;events.Add("Factory RETURNED");
                RequirePermission(scopedPermission,cancellation);
                events.Add("Open ENTER");RequirePermission(scopedPermission,cancellation);callPending=true;
                uint status=_retainedApi.Open(out device);callPending=false;
                events.Add("Open="+status);if(status!=0){uncertain=device!=0;throw new InvalidOperationException("Open failed.");}opened=true;
                RequirePermission(scopedPermission,cancellation);
                events.Add("Connect ENTER");RequirePermission(scopedPermission,cancellation);callPending=true;
                status=_retainedApi.ConnectCan500k(device,out channel);callPending=false;
                events.Add("Connect="+status);if(status!=0){uncertain=channel!=0;throw new InvalidOperationException("Connect failed.");}connected=true;
                RequirePermission(scopedPermission,cancellation);
                events.Add("Filter ENTER");RequirePermission(scopedPermission,cancellation);callPending=true;
                status=_retainedApi.StartExactFilter(channel,route.ResponseId,out filter);callPending=false;
                events.Add("Filter="+status);if(status!=0){uncertain=filter!=0;throw new InvalidOperationException("Filter failed.");}filtered=true;
                RequirePermission(scopedPermission,cancellation);
                result=GmModuleReadSession.RunInjected(route,new Link(_retainedApi,route,channel,scopedPermission,cancellation,events),scopedPermission,cancellation);
            } catch(OperationCanceledException) {result.Outcome="Cancelled";}
            catch(Exception e) {result.Outcome="AcquisitionRefusedOrFailed";events.Add(e.GetType().Name+": "+e.Message);}
            finally {
                uncertain|=callPending;
                if(filtered)TryCleanup("StopFilter",()=>_retainedApi.StopFilter(channel,filter),events,ref failedCleanup);
                if(connected)TryCleanup("Disconnect",()=>_retainedApi.Disconnect(channel),events,ref failedCleanup);
                if(opened)TryCleanup("Close",()=>_retainedApi.Close(device),events,ref failedCleanup);
                if(_retainedApi!=null && !uncertain && !failedCleanup) {
                    try {_retainedApi.Dispose();events.Add("Unload=Succeeded");cleanup="Succeeded";}
                    catch(Exception e) {failedCleanup=true;events.Add("Unload failed: "+e.GetType().Name+": "+e.Message);}
                }
                if(_retainedApi!=null) {
                    try {events.AddRange(_retainedApi.NativeTrace.Take(512));}
                    catch(Exception e) {failedCleanup=true;events.Add("Native trace failure: "+e.GetType().Name);}
                }
                if(uncertain || failedCleanup)cleanup=uncertain?"AcquisitionUncertain":"Failed";
                if(lease && !uncertain && !failedCleanup) {J2534ConnectionOwnership.Release(this);lease=false;_retainedApi=null;}
            }
            string readOutcome=result.Outcome;
            if(lease)result.Outcome="CleanupUnverified"; // Retain raw evidence, suppress accepted completion.
            return new NativeGmModuleReport {Result=result,ReadOutcome=readOutcome,CleanupOutcome=cleanup,
                Quarantined=lease,Events=events.AsReadOnly()};
        }
        internal static void RequirePermission(Func<bool> permission,CancellationToken cancellation)
        {cancellation.ThrowIfCancellationRequested();if(!permission())throw new InvalidOperationException("Module read permission absent/revoked.");}
        private static void TryCleanup(string name,Func<uint> call,Journal events,ref bool failed)
        {try {events.Add(name+" ENTER");uint status=call();events.Add(name+"="+status);if(status!=0)failed=true;}
            catch(Exception e) {failed=true;events.Add(name+" failed: "+e.GetType().Name+": "+e.Message);}}
        private sealed class Journal:List<string>
        {
            private readonly Action<string> _observer;
            public bool ObserverFailed {get;private set;}
            public Journal(Action<string> observer) {_observer=observer;}
            public new void Add(string value) {base.Add(value);if(_observer!=null)try {_observer(value);}catch {ObserverFailed=true;}}
            public new void AddRange(IEnumerable<string> values) {foreach(string value in values)Add(value);}
        }
        private sealed class Link:IGmModuleInjectedTransport
        {
            private readonly INativeGmModuleApi _api;private readonly GmModuleRoute _route;private readonly uint _channel;
            private readonly Func<bool> _permission;private readonly CancellationToken _cancellation;private readonly Journal _events;
            public Link(INativeGmModuleApi api,GmModuleRoute route,uint channel,Func<bool> permission,CancellationToken cancellation,Journal events)
            {_api=api;_route=route;_channel=channel;_permission=permission;_cancellation=cancellation;_events=events;}
            public void Send(byte[] frame)
            {
                try {
                    bool empty=false;
                    for(int i=0;i<4;i++) {
                        RequirePermission(_permission,_cancellation);
                        var stale=_api.ReadFrames(_channel,16,0);
                        if(stale==null || stale.Count>16)throw new InvalidOperationException("Invalid pre-write read count.");
                        _events.Add("PreWriteDrain="+stale.Count);
                        if(stale.Count==0 && _api.LastReadCount==0){empty=true;break;}
                    }
                    if(!empty)throw new InvalidOperationException("Receive queue never observed empty; write withheld.");
                    byte[] exact=(byte[])frame.Clone();_route.RequireRequest(exact);
                    RequirePermission(_permission,_cancellation);
                    _api.WriteExact(_channel,exact,_permission,_cancellation);
                } catch(Exception e) {_events.Add("Write failed: "+e.GetType().Name+": "+e.Message);throw;}
            }
            public IList<GmModuleFrame> Read(int maximum,int timeout)
            {try {return _api.ReadFrames(_channel,maximum,timeout);}
                catch(Exception e) {_events.Add("Read failed: "+e.GetType().Name+": "+e.Message);throw;}}
        }
    }
}
