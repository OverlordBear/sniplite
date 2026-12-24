// User-session shortcut host. Never runs as a Windows service.
#include <windows.h>
#include <cwchar>
#include <string>

namespace {
constexpr wchar_t title[]=L"SnipLite.Keys.6F04454B";
constexpr UINT Query=WM_APP+90, Stop=Query+1, Rebind=Query+2, Shot=Query+3;
HWND window;
HHOOK chord;
int mode=4, shot=0, video=0;
bool held=false;
std::wstring folder;
ULONGLONG last=0;

bool down(int key){return GetAsyncKeyState(key)<0;}
LRESULT CALLBACK filter(int code,WPARAM msg,LPARAM data){
    if(code==HC_ACTION && reinterpret_cast<KBDLLHOOKSTRUCT*>(data)->vkCode=='S'){
        if(msg==WM_KEYDOWN || msg==WM_SYSKEYDOWN){
            if(held)return 1;
            if((down(VK_LWIN)||down(VK_RWIN)) && down(VK_SHIFT) && !down(VK_MENU) && !down(VK_CONTROL)
                && PostMessageW(window,Shot,0,0)){held=true;return 1;}
        }else if(held && (msg==WM_KEYUP || msg==WM_SYSKEYUP)){held=false;return 1;}
    }
    return CallNextHookEx(nullptr,code,msg,data);
}
void release(){
    if(chord){UnhookWindowsHookEx(chord);chord=nullptr;}
    UnregisterHotKey(window,1);UnregisterHotKey(window,2);
    shot=video=0;held=false;
}
int bind(int id,UINT mods,UINT vk,int name){
    return RegisterHotKey(window,id,MOD_NOREPEAT|mods,vk)?name:0;
}
void configure(int m){
    release();mode=m;
    if(m==1){
        shot=bind(1,MOD_WIN|MOD_SHIFT,'S',1);
        if(!shot){
            chord=SetWindowsHookExW(WH_KEYBOARD_LL,filter,GetModuleHandleW(nullptr),0);
            if(chord)shot=1;
        }
    }
    if(m==2)shot=bind(1,0,VK_SNAPSHOT,3);
    if(!shot&&m!=3)shot=bind(1,3,'S',4);
    if(!shot&&m!=3)shot=bind(1,7,'S',6);
    if(m==1||m==2)video=bind(2,MOD_WIN|MOD_SHIFT,'R',2);
    if(!video)video=bind(2,3,'R',5);
    if(!video&&(m==0||m==3))video=bind(2,MOD_WIN|MOD_SHIFT,'R',2);
    if(!video)video=bind(2,7,'R',7);
}
DWORD launch(const wchar_t* arg,bool wait=false){
    std::wstring app=folder+L"SnipLite.exe",cmd=L"\""+app+L"\" "+arg;
    STARTUPINFOW si{};si.cb=sizeof(si);PROCESS_INFORMATION pi{};
    if(!CreateProcessW(app.c_str(),cmd.data(),nullptr,nullptr,FALSE,0,nullptr,folder.c_str(),&si,&pi))
        return ERROR_FILE_NOT_FOUND;
    CloseHandle(pi.hThread);
    DWORD rc=0;
    if(wait){
        if(WaitForSingleObject(pi.hProcess,10000)==WAIT_OBJECT_0)GetExitCodeProcess(pi.hProcess,&rc);
        else rc=ERROR_TIMEOUT;
    }else AllowSetForegroundWindow(pi.dwProcessId);
    CloseHandle(pi.hProcess);
    return rc;
}
LRESULT CALLBACK dispatch(HWND h,UINT msg,WPARAM w,LPARAM l){
    if(msg==Query)return ((mode+1)<<8)|(shot<<4)|video;
    if(msg==Stop||msg==WM_CLOSE){PostQuitMessage(0);return 1;}
    if(msg==Rebind&&w<4){configure((int)w);return 1;}
    if(msg==Shot||msg==WM_HOTKEY){
        auto now=GetTickCount64();
        if(!last || now-last>=400){
            last=now;
            if(launch(msg==WM_HOTKEY&&w==2?L"--record":L"--shot"))
                MessageBoxW(nullptr,L"无法启动轻截，请检查安装目录。",L"轻截",MB_ICONWARNING);
        }
        return 0;
    }
    return DefWindowProcW(h,msg,w,l);
}
}
int WINAPI wWinMain(HINSTANCE instance,HINSTANCE,LPWSTR args,int){
    if(!wcscmp(args,L"--stop")){
        if(HWND h=FindWindowW(nullptr,title))
            SendMessageTimeoutW(h,Stop,0,0,SMTO_ABORTIFHUNG,1000,nullptr);
        return 0;
    }
    wchar_t path[MAX_PATH];
    DWORD length=GetModuleFileNameW(nullptr,path,MAX_PATH);
    if(!length||length>=MAX_PATH)return 1;
    folder=std::wstring(path).substr(0,std::wstring(path).rfind(L'\\')+1);
    HANDLE stop=nullptr;
    int m=4;
    if(!wcscmp(args,L"--session")){
        // Only the user-session process reads preferences. The service never
        // reads user paths, screenshots, keystrokes or recording settings.
        DWORD enabled=0,size=sizeof(enabled);
        if(RegGetValueW(HKEY_CURRENT_USER,L"Software\\SnipLite",L"ServiceSignIn",
                         RRF_RT_REG_DWORD,nullptr,&enabled,&size)!=ERROR_SUCCESS||!enabled)return 0;
        DWORD rc=launch(L"--agent-mode",true);
        if(rc==104)return 0;
        if(rc<100||rc>103)return 1;
        m=(int)rc-100;
    }else if(args[0]>=L'0'&&args[0]<=L'3'&&!args[1])m=args[0]-L'0';
    else return 2;
    if(GetFileAttributesW((folder+L"SnipLite.Service.exe").c_str())!=INVALID_FILE_ATTRIBUTES)
        stop=OpenEventW(SYNCHRONIZE,FALSE,L"Global\\SnipLite.Stop.6F04454B");
    if(!wcscmp(args,L"--session")&&!stop)return 1;
    HANDLE mutex=CreateMutexW(nullptr,FALSE,L"Local\\SnipLite.Keys.6F04454B");
    if(!mutex||GetLastError()==ERROR_ALREADY_EXISTS)return 0;
    WNDCLASSW cls{};cls.lpfnWndProc=dispatch;cls.hInstance=instance;cls.lpszClassName=L"SnipLite.Agent";
    if(!RegisterClassW(&cls))return 1;
    window=CreateWindowExW(WS_EX_TOOLWINDOW,cls.lpszClassName,title,WS_POPUP,0,0,0,0,nullptr,nullptr,instance,nullptr);
    if(!window)return 1;
    configure(m);
    bool run=true;
    while(run){
        DWORD result=MsgWaitForMultipleObjectsEx(stop?1:0,&stop,INFINITE,QS_ALLINPUT,MWMO_INPUTAVAILABLE);
        if(result==WAIT_FAILED||(stop&&result==WAIT_OBJECT_0))break;
        MSG msg;
        while(PeekMessageW(&msg,nullptr,0,0,PM_REMOVE)){
            if(msg.message==WM_QUIT){run=false;break;}
            TranslateMessage(&msg);DispatchMessageW(&msg);
        }
    }
    release();DestroyWindow(window);CloseHandle(mutex);
    if(stop)CloseHandle(stop);
    return 0;
}
