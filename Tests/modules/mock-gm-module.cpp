// Compiled fake only. No vehicle, registry or vendor driver is used.
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <cstring>
struct MODULE_MSG {DWORD protocol,rx,tx,timestamp,size,extra;BYTE data[4128];};
static_assert(sizeof(MODULE_MSG)==4152,"ABI");
static bool opened=false,connected=false,filtered=false;
static DWORD responder=0,writeCalls=0,reads=0;
static bool mode(const char* name) {char value[80]={};GetEnvironmentVariableA("GM_MODULE_CASE",value,80);return std::strcmp(value,name)==0;}
static void log(const char* stage) {char path[MAX_PATH]={};if(!GetEnvironmentVariableA("GM_MODULE_NATIVE_LOG",path,MAX_PATH))return;
 HANDLE file=CreateFileA(path,FILE_APPEND_DATA,FILE_SHARE_READ,nullptr,OPEN_ALWAYS,FILE_ATTRIBUTE_NORMAL,nullptr);
 if(file==INVALID_HANDLE_VALUE)return;DWORD n=0;WriteFile(file,stage,static_cast<DWORD>(std::strlen(stage)),&n,nullptr);WriteFile(file,"\n",1,&n,nullptr);CloseHandle(file);}
static void reply(MODULE_MSG& m,bool terminal) {
 std::memset(&m,0,sizeof(m));m.protocol=5;m.data[2]=static_cast<BYTE>(responder>>8);m.data[3]=static_cast<BYTE>(responder);m.data[4]=0x81;
 m.size=responder==0x543?9:12;
 if(terminal || responder==0x549 || responder==0x554) {m.data[8]=static_cast<BYTE>(responder==0x543?0xF3:responder==0x541?0xFF:0x93);if(responder==0x549)m.data[9]=0xFB;}
 else {m.data[5]=responder==0x543?0xB9:0x47;m.data[6]=responder==0x543?2:0x65;m.data[7]=responder==0x543?0:0x29;m.data[8]=responder==0x543?0xD3:0x19;}
}
extern "C" {
__declspec(dllexport) DWORD __stdcall ModuleFixtureIdentity() {return 0x4D4F444C;}
__declspec(dllexport) DWORD __stdcall ModuleFixtureWriteCalls() {return writeCalls;}
__declspec(dllexport) DWORD __stdcall PassThruOpen(void*,DWORD* device) {log("OPEN");if(!device)return 7;*device=0;if(mode("openfail"))return 7;opened=true;*device=11;return 0;}
__declspec(dllexport) DWORD __stdcall PassThruConnect(DWORD device,DWORD protocol,DWORD flags,DWORD baud,DWORD* channel) {
 log("CONNECT");if(!channel)return 7;*channel=0;if(!opened || device!=11 || protocol!=5 || flags!=0 || baud!=500000 || mode("connectfail"))return 7;
 connected=true;*channel=22;return 0;}
__declspec(dllexport) DWORD __stdcall PassThruStartMsgFilter(DWORD channel,DWORD type,MODULE_MSG* mask,MODULE_MSG* pattern,void* flow,DWORD* filter) {
 log("FILTER");if(!filter)return 7;*filter=0;
 if(!connected || channel!=22 || type!=1 || !mask || !pattern || flow!=nullptr || mask->protocol!=5 || pattern->protocol!=5 || mask->size!=4 || pattern->size!=4 || mask->tx!=0 || pattern->tx!=0 || mode("filterfail"))return 7;
 const BYTE exact[4]={255,255,255,255};if(std::memcmp(mask->data,exact,4)!=0 || pattern->data[0]!=0 || pattern->data[1]!=0)return 7;
 responder=(static_cast<DWORD>(pattern->data[2])<<8)|pattern->data[3];if(responder!=0x541 && responder!=0x543 && responder!=0x549 && responder!=0x554)return 7;
 filtered=true;*filter=33;return 0;}
__declspec(dllexport) DWORD __stdcall PassThruWriteMsgs(DWORD channel,MODULE_MSG* m,DWORD* count,DWORD timeout) {
 log("WRITE_ENTER");writeCalls++;
 if(!opened || !connected || !filtered || channel!=22 || !m || !count || *count!=1 || timeout!=100 || m->protocol!=5 || m->rx!=0 || m->tx!=0 || m->extra!=0 || m->size!=12)return 7;
 BYTE expected[12]={0,0,2,static_cast<BYTE>(responder-0x500),3,0xA9,0x81,0x12,0,0,0,0};
 if(std::memcmp(m->data,expected,12)!=0)return 7;
 if(mode("writefail")){*count=0;return 7;}if(mode("partialwrite")){*count=0;return 0;}return 0;}
__declspec(dllexport) DWORD __stdcall PassThruReadMsgs(DWORD channel,MODULE_MSG* frames,DWORD* count,DWORD timeout) {
 log("READ");if(!connected || !filtered || channel!=22 || !frames || !count || *count<2 || *count>16 || timeout>100)return 7;
 if(writeCalls==0) {if(mode("queuebusy")){reply(frames[0],false);*count=1;return 0;}if(mode("queueindication")){reply(frames[0],false);frames[0].rx=1;*count=1;return 0;}*count=0;return 0x10;}
 reads++;if(mode("readfail")){*count=0;return 7;}if(mode("badcount")){*count=17;return 0;}
 if(mode("empty")){*count=0;return 9;}
 if(mode("indication") && reads==1){reply(frames[0],false);frames[0].rx=1;*count=1;return 0;}
 reply(frames[0],false);reply(frames[1],true);*count=responder==0x549 || responder==0x554?1:2;
 if(mode("wrongsource"))frames[0].data[3]++;
 if(mode("badprotocol"))frames[0].protocol=6;
 if(mode("badextra"))frames[0].extra=1;
 if(mode("badsize"))frames[0].size=5000;
 if(mode("timeoutdata"))return 9;
 return 0;}
__declspec(dllexport) DWORD __stdcall PassThruStopMsgFilter(DWORD channel,DWORD filter) {log("STOP");if(channel!=22 || filter!=33 || !filtered || mode("stopfail"))return 7;filtered=false;return 0;}
__declspec(dllexport) DWORD __stdcall PassThruDisconnect(DWORD channel) {log("DISCONNECT");if(channel!=22 || !connected || mode("disconnectfail"))return 7;connected=false;filtered=false;return 0;}
__declspec(dllexport) DWORD __stdcall PassThruClose(DWORD device) {log("CLOSE");if(device!=11 || !opened || mode("closefail"))return 7;opened=false;return 0;}
}
