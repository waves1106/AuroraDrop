// SPDX-License-Identifier: GPL-2.0-only
// Standalone Windows SDK reproducer. No Aurora DLL, shader, WPF, audio, injection or hooks.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <winternl.h>
#include <d3d11.h>
#include <dxgi1_2.h>
#include <dcomp.h>
#include <wrl/client.h>
#include <psapi.h>
#include <map>
#include <vector>
#include <string>
#include <fstream>
#include <iostream>
#include <chrono>
using Microsoft::WRL::ComPtr;
using QueryProcess=LONG(NTAPI*)(HANDLE,ULONG,PVOID,ULONG,PULONG);
using QueryObject=LONG(NTAPI*)(HANDLE,ULONG,PVOID,ULONG,PULONG);
struct Entry{HANDLE handle;ULONG_PTR references,pointers;ULONG access,type,attributes,reserved;};
static_assert(sizeof(void*)==8 && sizeof(Entry)==40,"Build the probe for Windows x64");
struct Counts{DWORD total=0;size_t section=0,mutant=0;};
static Counts snapshot(){
    Counts c;GetProcessHandleCount(GetCurrentProcess(),&c.total);
    auto dll=GetModuleHandleW(L"ntdll.dll");
    auto qo=reinterpret_cast<QueryObject>(GetProcAddress(dll,"NtQueryObject"));
    auto qp=reinterpret_cast<QueryProcess>(GetProcAddress(dll,"NtQueryInformationProcess"));
    std::vector<BYTE> types(2*1024*1024),handles(types.size());ULONG needed=0;
    if(qo(nullptr,3,types.data(),static_cast<ULONG>(types.size()),&needed)<0)throw "Object type query failed";
    std::map<ULONG,std::wstring> names;auto ptr=types.data()+sizeof(void*);
    for(ULONG i=0;i<*reinterpret_cast<ULONG*>(types.data());i++){
        auto name=reinterpret_cast<UNICODE_STRING*>(ptr);names[ptr[90]]=std::wstring(name->Buffer,name->Length/2);
        ptr=reinterpret_cast<BYTE*>((reinterpret_cast<ULONG_PTR>(ptr)+104+name->MaximumLength+7)&~static_cast<ULONG_PTR>(7));
    }
    if(qp(GetCurrentProcess(),51,handles.data(),static_cast<ULONG>(handles.size()),&needed)<0)throw "Handle snapshot failed";
    auto entries=reinterpret_cast<Entry*>(handles.data()+2*sizeof(ULONG_PTR));
    for(size_t i=0;i<*reinterpret_cast<ULONG_PTR*>(handles.data());i++){auto name=names[entries[i].type];if(name==L"Section")c.section++;if(name==L"Mutant")c.mutant++;}
    return c;
}
static void check(HRESULT hr){if(FAILED(hr)){std::cerr<<"HRESULT="<<std::hex<<hr<<"\n";throw "Graphics API failed";}}
static LRESULT CALLBACK proc(HWND h,UINT m,WPARAM w,LPARAM l){if(m==WM_NCHITTEST)return HTTRANSPARENT;return DefWindowProcW(h,m,w,l);}
struct Surface{
    ComPtr<IDXGISwapChain1> swap;ComPtr<ID3D11RenderTargetView> view;
    ComPtr<IDCompositionDevice> composition;ComPtr<IDCompositionTarget> target;ComPtr<IDCompositionVisual> visual;
    void create(ID3D11Device* device,IDXGIFactory2* factory,HWND window,bool compose){
        DXGI_SWAP_CHAIN_DESC1 d{};d.Width=64;d.Height=64;d.Format=DXGI_FORMAT_B8G8R8A8_UNORM;d.SampleDesc.Count=1;d.BufferCount=2;d.BufferUsage=DXGI_USAGE_RENDER_TARGET_OUTPUT;d.SwapEffect=DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL;d.AlphaMode=DXGI_ALPHA_MODE_PREMULTIPLIED;
        check(factory->CreateSwapChainForComposition(device,&d,nullptr,&swap));
        ComPtr<ID3D11Texture2D> texture;check(swap->GetBuffer(0,IID_PPV_ARGS(&texture)));check(device->CreateRenderTargetView(texture.Get(),nullptr,&view));
        if(compose){ComPtr<IDXGIDevice> dxgi;check(device->QueryInterface(IID_PPV_ARGS(&dxgi)));check(DCompositionCreateDevice(dxgi.Get(),IID_PPV_ARGS(&composition)));check(composition->CreateTargetForHwnd(window,TRUE,&target));check(composition->CreateVisual(&visual));check(visual->SetContent(swap.Get()));check(target->SetRoot(visual.Get()));check(composition->Commit());}
    }
    void release(ID3D11DeviceContext* context){if(target)target->SetRoot(nullptr);if(visual)visual->SetContent(nullptr);if(composition)check(composition->Commit());visual.Reset();target.Reset();composition.Reset();view.Reset();swap.Reset();context->ClearState();context->Flush();}
};
int wmain(int argc,wchar_t** argv){
    if(argc!=6){std::cerr<<"Usage: MinimalComposition reuse|rebuild|device-rebuild|device-only cycles hardware|warp composition|swap-only output.csv\n";return 2;}
    auto init=CoInitializeEx(nullptr,COINIT_MULTITHREADED);if(FAILED(init))return 3;
    HWND window=nullptr;int result=0;
    try{
        const std::wstring mode=argv[1];
        const bool reuse=mode==L"reuse",deviceOnly=mode==L"device-only",rebuildDevice=mode==L"device-rebuild"||deviceOnly,warp=std::wstring(argv[3])==L"warp",compose=std::wstring(argv[4])==L"composition";int cycles=_wtoi(argv[2]);
        if(mode!=L"reuse"&&mode!=L"rebuild"&&mode!=L"device-rebuild"&&mode!=L"device-only")throw "Invalid mode";
        if(std::wstring(argv[3])!=L"hardware"&&!warp)throw "Invalid adapter";
        if(std::wstring(argv[4])!=L"swap-only"&&!compose)throw "Invalid composition option";
        if(GetFileAttributesW(argv[5])!=INVALID_FILE_ATTRIBUTES)throw "Output already exists; choose a fresh path";
        if(cycles<1||cycles>10000)throw "Invalid cycles";
        WNDCLASSW wc{};wc.lpfnWndProc=proc;wc.hInstance=GetModuleHandleW(nullptr);wc.lpszClassName=L"MinimalCompositionProbe";if(!RegisterClassW(&wc))throw "RegisterClass failed";
        window=CreateWindowExW(WS_EX_NOREDIRECTIONBITMAP|WS_EX_TRANSPARENT|WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE,wc.lpszClassName,L"MinimalCompositionProbe",WS_POPUP,0,0,64,64,nullptr,nullptr,wc.hInstance,nullptr);if(!window)throw "CreateWindow failed";
        ComPtr<ID3D11Device> device;ComPtr<ID3D11DeviceContext> context;D3D_FEATURE_LEVEL level;
        ComPtr<IDXGIDevice> dxgi;ComPtr<IDXGIAdapter> adapter;ComPtr<IDXGIFactory2> factory;
        auto createDevice=[&](){check(D3D11CreateDevice(nullptr,warp?D3D_DRIVER_TYPE_WARP:D3D_DRIVER_TYPE_HARDWARE,nullptr,D3D11_CREATE_DEVICE_BGRA_SUPPORT,nullptr,0,D3D11_SDK_VERSION,&device,&level,&context));check(device.As(&dxgi));check(dxgi->GetAdapter(&adapter));check(adapter->GetParent(IID_PPV_ARGS(&factory)));};
        auto releaseDevice=[&](){factory.Reset();adapter.Reset();dxgi.Reset();context.Reset();device.Reset();};
        createDevice();DXGI_ADAPTER_DESC desc{};adapter->GetDesc(&desc);std::wcout<<L"adapter="<<desc.Description<<L"\n";
        std::ofstream csv{std::wstring(argv[5])};if(!csv)throw "CSV open failed";csv<<"phase,cycle,created,destroyed,handles,sections,mutants,nvspcap_loaded,elapsed_seconds\n";int created=0,destroyed=0;auto start=std::chrono::steady_clock::now();
        auto sample=[&](const char* phase,int cycle){auto c=snapshot();csv<<phase<<','<<cycle<<','<<created<<','<<destroyed<<','<<c.total<<','<<c.section<<','<<c.mutant<<','<<(GetModuleHandleW(L"nvspcap64.dll")?1:0)<<','<<std::chrono::duration<double>(std::chrono::steady_clock::now()-start).count()<<std::endl;};
        Surface surface;sample("initial",0);
        for(int i=0;i<cycles;i++){
            if(rebuildDevice&&i>0)createDevice();
            if(!deviceOnly){
                if(!reuse||i==0){surface.create(device.Get(),factory.Get(),window,compose);created++;}
                const float transparent[]={0,0,0,0};context->ClearRenderTargetView(surface.view.Get(),transparent);check(surface.swap->Present(0,0));
                if(!reuse){surface.release(context.Get());destroyed++;}
            }
            if(rebuildDevice)releaseDevice();
            MSG message;while(PeekMessageW(&message,nullptr,0,0,PM_REMOVE)){TranslateMessage(&message);DispatchMessageW(&message);}Sleep(10);
            if(i%10==0||i==cycles-1)sample(i<50?"warmup":"running",i+1);
        }
        if(reuse){surface.release(context.Get());destroyed++;}sample("released",cycles);Sleep(10000);sample("cooldown",cycles);
    }catch(const char* e){std::cerr<<e<<"\n";result=1;}
    if(window)DestroyWindow(window);CoUninitialize();return result;
}
