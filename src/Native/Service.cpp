// Session 0 supervisor. It only starts the fixed, adjacent agent executable
// under the interactive user's token. No capture or input APIs run here.
#include <windows.h>
#include <wtsapi32.h>
#include <userenv.h>
#include <sddl.h>
#include <string>
#include <map>
#include <vector>

namespace {
constexpr wchar_t name[]=L"SnipLite";
constexpr wchar_t display[]=L"SnipLite 轻截";
std::wstring directory, image;
SERVICE_STATUS_HANDLE statusHandle;
HANDLE stopping,changed;
void report(DWORD state,DWORD error=0){
    SERVICE_STATUS s{};
    s.dwServiceType=SERVICE_WIN32_OWN_PROCESS;
    s.dwCurrentState=state;
    s.dwWin32ExitCode=error;
    if(state==SERVICE_RUNNING)s.dwControlsAccepted=SERVICE_ACCEPT_STOP|SERVICE_ACCEPT_SHUTDOWN|SERVICE_ACCEPT_SESSIONCHANGE;
    if(state==SERVICE_START_PENDING||state==SERVICE_STOP_PENDING){s.dwCheckPoint=1;s.dwWaitHint=15000;}
    SetServiceStatus(statusHandle,&s);
}
DWORD WINAPI control(DWORD op,DWORD,void*,void*){
    switch(op){
        case SERVICE_CONTROL_STOP:
        case SERVICE_CONTROL_SHUTDOWN:SetEvent(stopping);break;
        case SERVICE_CONTROL_SESSIONCHANGE:SetEvent(changed);break;
        case SERVICE_CONTROL_INTERROGATE:break;
        default:return ERROR_CALL_NOT_IMPLEMENTED;
    }
    return NO_ERROR;
}
struct Session {
    HANDLE process=nullptr;
    bool seen=false,retired=false;
    ULONGLONG retry=0;
    ~Session(){if(process)CloseHandle(process);}
    void check(DWORD id){
        if(retired)return;
        if(process){
            if(WaitForSingleObject(process,0)!=WAIT_OBJECT_0)return;
            DWORD code=1;GetExitCodeProcess(process,&code);
            CloseHandle(process);process=nullptr;
            // "完全退出" and disabled login are intentional, unlike a crash.
            if(!code){retired=true;return;}
        }
        if(GetTickCount64()<retry)return;
        retry=GetTickCount64()+5000;
        HANDLE token=nullptr;
        if(!WTSQueryUserToken(id,&token))return;
        void* environment=nullptr;
        if(CreateEnvironmentBlock(&environment,token,FALSE)){
            std::wstring agent=directory+L"SnipLite.Agent.exe";
            std::wstring cmd=L"\""+agent+L"\" --session";
            wchar_t desktop[]=L"winsta0\\default";
            STARTUPINFOW si{};si.cb=sizeof(si);si.lpDesktop=desktop;
            PROCESS_INFORMATION pi{};
            if(CreateProcessAsUserW(token,agent.c_str(),cmd.data(),nullptr,nullptr,FALSE,
                                     CREATE_UNICODE_ENVIRONMENT,environment,directory.c_str(),&si,&pi)){
                CloseHandle(pi.hThread);process=pi.hProcess;
            }
            DestroyEnvironmentBlock(environment);
        }
        CloseHandle(token);
    }
};
void reconcile(std::map<DWORD,Session>& sessions){
    WTS_SESSION_INFOW* list=nullptr;
    DWORD count=0;
    if(!WTSEnumerateSessionsW(WTS_CURRENT_SERVER_HANDLE,0,1,&list,&count))return;
    for(auto& pair:sessions)pair.second.seen=false;
    for(DWORD i=0;i<count;i++){
        DWORD id=list[i].SessionId;
        if(id==0)continue;
        auto& session=sessions[id];session.seen=true;
        if(list[i].State==WTSActive&&WaitForSingleObject(stopping,0)==WAIT_TIMEOUT)session.check(id);
    }
    WTSFreeMemory(list);
    for(auto it=sessions.begin();it!=sessions.end();){
        if(!it->second.seen)it=sessions.erase(it);else ++it;
    }
}
HANDLE makeStopEvent(){
    PSECURITY_DESCRIPTOR sd=nullptr;
    // Authenticated users can wait, only SYSTEM can signal.
    if(!ConvertStringSecurityDescriptorToSecurityDescriptorW(
       L"D:P(A;;GA;;;SY)(A;;0x00100000;;;AU)",SDDL_REVISION_1,&sd,nullptr))return nullptr;
    SECURITY_ATTRIBUTES sa{sizeof(sa),sd,FALSE};
    HANDLE event=CreateEventW(&sa,TRUE,FALSE,L"Global\\SnipLite.Stop.6F04454B");
    LocalFree(sd);
    if(event)ResetEvent(event);
    return event;
}
void WINAPI serviceMain(DWORD,wchar_t**){
    statusHandle=RegisterServiceCtrlHandlerExW(name,control,nullptr);
    if(!statusHandle)return;
    report(SERVICE_START_PENDING);
    stopping=CreateEventW(nullptr,TRUE,FALSE,nullptr);
    changed=CreateEventW(nullptr,FALSE,FALSE,nullptr);
    HANDLE stopAgent=makeStopEvent();
    if(!stopping||!changed||!stopAgent){report(SERVICE_STOPPED,ERROR_INVALID_HANDLE);return;}
    report(SERVICE_RUNNING);
    std::map<DWORD,Session> sessions;
    HANDLE events[]={stopping,changed};
    do{
        reconcile(sessions);
    }while(WaitForMultipleObjects(2,events,FALSE,5000)!=WAIT_OBJECT_0);
    report(SERVICE_STOP_PENDING);
    SetEvent(stopAgent);
    ULONGLONG until=GetTickCount64()+5000;
    for(auto& pair:sessions){
        ULONGLONG now=GetTickCount64();
        if(pair.second.process&&now<until)WaitForSingleObject(pair.second.process,(DWORD)(until-now));
    }
    sessions.clear();
    CloseHandle(stopAgent);CloseHandle(changed);CloseHandle(stopping);
    report(SERVICE_STOPPED);
}
struct ScHandle {
    SC_HANDLE h;
    ~ScHandle(){if(h)CloseServiceHandle(h);}
};
DWORD manage(bool install,bool remove){
    ScHandle manager{OpenSCManagerW(nullptr,nullptr,SC_MANAGER_CONNECT|(install?SC_MANAGER_CREATE_SERVICE:0))};
    if(!manager.h)return GetLastError();
    std::wstring quoted=L"\""+image+L"\"";
    ScHandle service{OpenServiceW(manager.h,name,SERVICE_QUERY_CONFIG|SERVICE_QUERY_STATUS|SERVICE_STOP|
                       (install?SERVICE_CHANGE_CONFIG|SERVICE_START:0)|(remove?DELETE:0))};
    if(!service.h){
        DWORD error=GetLastError();
        if(error!=ERROR_SERVICE_DOES_NOT_EXIST)return error;
        if(!install)return 0;
        service.h=CreateServiceW(manager.h,name,display,SERVICE_QUERY_STATUS|SERVICE_CHANGE_CONFIG|SERVICE_START,
            SERVICE_WIN32_OWN_PROCESS,SERVICE_AUTO_START,SERVICE_ERROR_NORMAL,quoted.c_str(),
            nullptr,nullptr,nullptr,nullptr,nullptr);
        if(!service.h)return GetLastError();
    }else{
        DWORD needed=0;
        std::vector<BYTE> buf(8192);
        auto config=reinterpret_cast<QUERY_SERVICE_CONFIGW*>(buf.data());
        if(!QueryServiceConfigW(service.h,config,(DWORD)buf.size(),&needed))return GetLastError();
        if(_wcsicmp(config->lpBinaryPathName,quoted.c_str()))return ERROR_DUP_NAME;
        // Upgrade the original display name while preserving any local customization.
        if(install && !wcscmp(config->lpDisplayName,L"轻截 SnipLite") &&
           !ChangeServiceConfigW(service.h,SERVICE_NO_CHANGE,SERVICE_NO_CHANGE,SERVICE_NO_CHANGE,
                                 nullptr,nullptr,nullptr,nullptr,nullptr,nullptr,display))return GetLastError();
    }
    if(install){
        wchar_t description[]=L"在已启用轻截的用户登录后管理快捷键代理。截图与录屏由桌面应用按需执行。";
        SERVICE_DESCRIPTIONW desc{description};
        ChangeServiceConfig2W(service.h,SERVICE_CONFIG_DESCRIPTION,&desc);
        SC_ACTION actions[]={{SC_ACTION_RESTART,5000},{SC_ACTION_RESTART,15000},{SC_ACTION_NONE,0}};
        SERVICE_FAILURE_ACTIONSW policy{86400,nullptr,nullptr,3,actions};
        if(!ChangeServiceConfig2W(service.h,SERVICE_CONFIG_FAILURE_ACTIONS,&policy))return GetLastError();
        if(!StartServiceW(service.h,0,nullptr)&&GetLastError()!=ERROR_SERVICE_ALREADY_RUNNING)return GetLastError();
    }else{
        SERVICE_STATUS result{};
        if(!ControlService(service.h,SERVICE_CONTROL_STOP,&result)&&GetLastError()!=ERROR_SERVICE_NOT_ACTIVE)return GetLastError();
    }
    for(int i=0;i<150;i++){
        SERVICE_STATUS s{};
        if(!QueryServiceStatus(service.h,&s))return GetLastError();
        if(s.dwCurrentState==(install?SERVICE_RUNNING:SERVICE_STOPPED)){
            if(remove&&!DeleteService(service.h))return GetLastError();
            return 0;
        }
        if(install&&s.dwCurrentState==SERVICE_STOPPED)return s.dwWin32ExitCode?s.dwWin32ExitCode:ERROR_SERVICE_NOT_ACTIVE;
        Sleep(100);
    }
    return ERROR_TIMEOUT;
}
}
int WINAPI wWinMain(HINSTANCE,HINSTANCE,LPWSTR arg,int){
    wchar_t path[MAX_PATH];
    DWORD len=GetModuleFileNameW(nullptr,path,MAX_PATH);
    if(!len||len>=MAX_PATH)return ERROR_BAD_PATHNAME;
    image=path;directory=image.substr(0,image.rfind(L'\\')+1);
    if(!wcscmp(arg,L"--install"))return manage(true,false);
    if(!wcscmp(arg,L"--stop"))return manage(false,false);
    if(!wcscmp(arg,L"--remove"))return manage(false,true);
    if(*arg)return ERROR_INVALID_PARAMETER;
    SERVICE_TABLE_ENTRYW table[]={{const_cast<LPWSTR>(name),serviceMain},{nullptr,nullptr}};
    return StartServiceCtrlDispatcherW(table)?0:(int)GetLastError();
}
