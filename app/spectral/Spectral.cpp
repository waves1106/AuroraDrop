// SPDX-License-Identifier: GPL-2.0-only
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <d3d11.h>
#include <dxgi1_3.h>
#include <dcomp.h>
#include <d3dcompiler.h>
#include <wincodec.h>
#include <wrl/client.h>
#include <atomic>
#include <array>
#include <algorithm>
#include <chrono>
#include <cmath>
#include <future>
#include <mutex>
#include <string>
#include <thread>
#include <vector>
#include <stdexcept>
using Microsoft::WRL::ComPtr;
using Clock=std::chrono::steady_clock;
static std::atomic<int> liveSurfaces{0};
static std::atomic<unsigned long long> totalFrames{0};
struct Failure { HRESULT code; };
static void check(HRESULT hr){if(FAILED(hr))throw Failure{hr};}
struct Metrics {
    unsigned long long frames=0;
    double elapsed=0,meanMs=0,p95Ms=0,gpuMs=0;
    unsigned int presentCount=0,presentRefreshCount=0;
    int statisticsValid=0,deviceRestarts=0;
    unsigned int premultipliedViolations=0,zeroAlphaColor=0;
    wchar_t adapter[128]{};
    double p50Ms=0,p99Ms=0;
    double burst0Qpc=0,burst1Qpc=0,burst2Qpc=0,burst3Qpc=0,burst4Qpc=0,maxBurstSubmissionDelayMs=0;
    int burstTimelineId=0;
};
struct Renderer {
    int x,y,width,height;std::wstring shader;
    std::thread worker;HANDLE stop=CreateEventW(nullptr,TRUE,FALSE,nullptr),changed=CreateEventW(nullptr,FALSE,FALSE,nullptr);HWND hwnd=nullptr;
    std::atomic<bool> visible{true},resetAnimation{false};
    std::mutex mutex;std::array<float,96> settings{};Metrics stats{};std::vector<double> intervals;
    double validationClock=-1;
    double activationAnchor=-1;
    std::wstring capture;std::shared_ptr<std::promise<HRESULT>> captureDone;
    std::atomic<HRESULT> failure{S_OK},injectedFailure{S_OK};
    ComPtr<ID3D11Device> device;ComPtr<ID3D11DeviceContext> context;ComPtr<IDXGISwapChain1> swap;
    ComPtr<IDCompositionDevice> composition;ComPtr<IDCompositionTarget> target;ComPtr<IDCompositionVisual> visual;
    ComPtr<ID3D11RenderTargetView> view;ComPtr<ID3D11VertexShader> vs;ComPtr<ID3D11PixelShader> ps;ComPtr<ID3D11Buffer> constants;
    struct Query {ComPtr<ID3D11Query> disjoint,start,end;bool pending=false;};
    std::array<Query,8> queries;size_t queryIndex=0;HANDLE latency=nullptr;
    Renderer(int px,int py,int w,int h,const wchar_t* file):x(px),y(py),width(w),height(h),shader(file){intervals.reserve(16384);}
    ~Renderer(){if(worker.joinable()){SetEvent(stop);worker.join();}CloseHandle(stop);CloseHandle(changed);}
    static LRESULT CALLBACK procedure(HWND h,UINT msg,WPARAM wp,LPARAM lp){
        if(msg==WM_NCHITTEST)return HTTRANSPARENT;
        if(msg==WM_MOUSEACTIVATE)return MA_NOACTIVATE;
        if(msg==WM_ERASEBKGND)return 1;
        return DefWindowProcW(h,msg,wp,lp);
    }
    void initialize(){
        D3D_FEATURE_LEVEL level;
        check(D3D11CreateDevice(nullptr,D3D_DRIVER_TYPE_HARDWARE,nullptr,D3D11_CREATE_DEVICE_BGRA_SUPPORT,nullptr,0,D3D11_SDK_VERSION,&device,&level,&context));
        ComPtr<IDXGIDevice> dxgi;check(device.As(&dxgi));ComPtr<IDXGIAdapter> adapter;check(dxgi->GetAdapter(&adapter));
        DXGI_ADAPTER_DESC desc{};adapter->GetDesc(&desc);{std::lock_guard lock(mutex);wcsncpy_s(stats.adapter,desc.Description,_TRUNCATE);}
        ComPtr<IDXGIFactory2> factory;check(adapter->GetParent(IID_PPV_ARGS(&factory)));
        DXGI_SWAP_CHAIN_DESC1 sc{};sc.Width=static_cast<UINT>(width);sc.Height=static_cast<UINT>(height);sc.Format=DXGI_FORMAT_B8G8R8A8_UNORM;
        sc.SampleDesc.Count=1;sc.BufferUsage=DXGI_USAGE_RENDER_TARGET_OUTPUT;sc.BufferCount=2;sc.Scaling=DXGI_SCALING_STRETCH;
        sc.SwapEffect=DXGI_SWAP_EFFECT_FLIP_SEQUENTIAL;sc.AlphaMode=DXGI_ALPHA_MODE_PREMULTIPLIED;sc.Flags=DXGI_SWAP_CHAIN_FLAG_FRAME_LATENCY_WAITABLE_OBJECT;
        check(factory->CreateSwapChainForComposition(device.Get(),&sc,nullptr,&swap));
        ComPtr<IDXGISwapChain2> swap2;if(SUCCEEDED(swap.As(&swap2))){swap2->SetMaximumFrameLatency(1);latency=swap2->GetFrameLatencyWaitableObject();}
        ComPtr<ID3D11Texture2D> buffer;check(swap->GetBuffer(0,IID_PPV_ARGS(&buffer)));check(device->CreateRenderTargetView(buffer.Get(),nullptr,&view));
        check(DCompositionCreateDevice(dxgi.Get(),IID_PPV_ARGS(&composition)));check(composition->CreateTargetForHwnd(hwnd,TRUE,&target));
        check(composition->CreateVisual(&visual));check(visual->SetContent(swap.Get()));check(target->SetRoot(visual.Get()));check(composition->Commit());
        ComPtr<ID3DBlob> vertex,pixel,error;
        auto compile=[&](const char* entry,const char* model,ID3DBlob** blob){
            auto hr=D3DCompileFromFile(shader.c_str(),nullptr,D3D_COMPILE_STANDARD_FILE_INCLUDE,entry,model,D3DCOMPILE_ENABLE_STRICTNESS|D3DCOMPILE_OPTIMIZATION_LEVEL3,0,blob,&error);
            if(FAILED(hr)&&error)OutputDebugStringA(static_cast<const char*>(error->GetBufferPointer()));check(hr);
        };
        auto stem=shader.substr(0,shader.find_last_of(L'.'));
        if(FAILED(D3DReadFileToBlob((stem+L".vs.cso").c_str(),&vertex)))compile("VS","vs_5_0",&vertex);
        if(FAILED(D3DReadFileToBlob((stem+L".ps.cso").c_str(),&pixel)))compile("PS","ps_5_0",&pixel);
        check(device->CreateVertexShader(vertex->GetBufferPointer(),vertex->GetBufferSize(),nullptr,&vs));
        check(device->CreatePixelShader(pixel->GetBufferPointer(),pixel->GetBufferSize(),nullptr,&ps));
        D3D11_BUFFER_DESC cb{};cb.ByteWidth=384;cb.Usage=D3D11_USAGE_DYNAMIC;cb.BindFlags=D3D11_BIND_CONSTANT_BUFFER;cb.CPUAccessFlags=D3D11_CPU_ACCESS_WRITE;
        check(device->CreateBuffer(&cb,nullptr,&constants));
        for(auto& q:queries){D3D11_QUERY_DESC qd{D3D11_QUERY_TIMESTAMP_DISJOINT,0};check(device->CreateQuery(&qd,&q.disjoint));qd.Query=D3D11_QUERY_TIMESTAMP;check(device->CreateQuery(&qd,&q.start));check(device->CreateQuery(&qd,&q.end));q.pending=false;}
    }
    void release(){
        if(target)target->SetRoot(nullptr);
        if(visual)visual->SetContent(nullptr);
        if(composition)composition->Commit();
        if(context){context->ClearState();context->Flush();}
        for(auto& q:queries){q.disjoint.Reset();q.start.Reset();q.end.Reset();q.pending=false;}
        constants.Reset();vs.Reset();ps.Reset();view.Reset();visual.Reset();target.Reset();composition.Reset();swap.Reset();context.Reset();device.Reset();
        if(latency){CloseHandle(latency);latency=nullptr;}
    }
    HRESULT save(const std::wstring& path){
        try{
            if(GetFileAttributesW(path.c_str())!=INVALID_FILE_ATTRIBUTES)return HRESULT_FROM_WIN32(ERROR_FILE_EXISTS);
            ComPtr<ID3D11Texture2D> source;check(swap->GetBuffer(0,IID_PPV_ARGS(&source)));D3D11_TEXTURE2D_DESC desc{};source->GetDesc(&desc);
            desc.Usage=D3D11_USAGE_STAGING;desc.BindFlags=0;desc.CPUAccessFlags=D3D11_CPU_ACCESS_READ;desc.MiscFlags=0;
            ComPtr<ID3D11Texture2D> staging;check(device->CreateTexture2D(&desc,nullptr,&staging));context->CopyResource(staging.Get(),source.Get());
            D3D11_MAPPED_SUBRESOURCE mapped{};check(context->Map(staging.Get(),0,D3D11_MAP_READ,0,&mapped));
            std::vector<unsigned char> pixels(static_cast<size_t>(width)*height*4);
            unsigned int violations=0,zeroColor=0;
            for(int row=0;row<height;row++){
                auto* input=static_cast<unsigned char*>(mapped.pData)+static_cast<size_t>(row)*mapped.RowPitch;auto* output=pixels.data()+static_cast<size_t>(row)*width*4;
                for(int col=0;col<width;col++){auto* a=input+col*4;auto* b=output+col*4;for(int c=0;c<3;c++){if(static_cast<unsigned>(a[c])>static_cast<unsigned>(a[3])+1u)violations++;if(a[3]==0&&a[c]!=0)zeroColor++;}
                    for(int c=0;c<3;c++)b[c]=a[3]?static_cast<unsigned char>(std::min(255u,(static_cast<unsigned>(a[c])*255u+a[3]/2u)/a[3])):0;b[3]=a[3];}
            }context->Unmap(staging.Get(),0);
            {std::lock_guard lock(mutex);stats.premultipliedViolations=violations;stats.zeroAlphaColor=zeroColor;}
            ComPtr<IWICImagingFactory> factory;check(CoCreateInstance(CLSID_WICImagingFactory,nullptr,CLSCTX_INPROC_SERVER,IID_PPV_ARGS(&factory)));
            ComPtr<IWICStream> stream;check(factory->CreateStream(&stream));check(stream->InitializeFromFilename(path.c_str(),GENERIC_WRITE));
            ComPtr<IWICBitmapEncoder> encoder;check(factory->CreateEncoder(GUID_ContainerFormatPng,nullptr,&encoder));check(encoder->Initialize(stream.Get(),WICBitmapEncoderNoCache));
            ComPtr<IWICBitmapFrameEncode> frame;check(encoder->CreateNewFrame(&frame,nullptr));check(frame->Initialize(nullptr));check(frame->SetSize(static_cast<UINT>(width),static_cast<UINT>(height)));
            auto format=GUID_WICPixelFormat32bppBGRA;check(frame->SetPixelFormat(&format));check(frame->WritePixels(static_cast<UINT>(height),static_cast<UINT>(width*4),static_cast<UINT>(pixels.size()),pixels.data()));check(frame->Commit());check(encoder->Commit());return S_OK;
        }catch(Failure f){return f.code;}catch(...){return E_FAIL;}
    }
    void run(std::promise<HRESULT> ready){
        CoInitializeEx(nullptr,COINIT_MULTITHREADED);bool announced=false,counted=false;
        try{
            WNDCLASSEXW wc{sizeof(wc)};wc.lpfnWndProc=procedure;wc.hInstance=GetModuleHandleW(nullptr);wc.lpszClassName=L"AuroraSpectralComposition";RegisterClassExW(&wc);
            hwnd=CreateWindowExW(WS_EX_NOREDIRECTIONBITMAP|WS_EX_LAYERED|WS_EX_TRANSPARENT|WS_EX_TOOLWINDOW|WS_EX_NOACTIVATE|WS_EX_TOPMOST,wc.lpszClassName,L"Aurora Spectral Engine",WS_POPUP,x,y,width,height,nullptr,nullptr,wc.hInstance,nullptr);
            if(!hwnd)check(HRESULT_FROM_WIN32(GetLastError()));
            SetLayeredWindowAttributes(hwnd,0,255,LWA_ALPHA);initialize();ShowWindow(hwnd,SW_SHOWNOACTIVATE);liveSurfaces++;counted=true;ready.set_value(S_OK);announced=true;
            auto start=Clock::now(),previous=start;bool first=true;float lastMode=-1;auto modeStart=start;
            auto clockPrevious=start;float flow=0,reveal=0,presence=0,level=.18f,thinking=.12f,phaseClock=0;
            while(WaitForSingleObject(stop,0)!=WAIT_OBJECT_0){
                if(!visible.load()){ShowWindow(hwnd,SW_HIDE);HANDLE idle[]={stop,changed};WaitForMultipleObjects(2,idle,FALSE,INFINITE);continue;}
                if(!IsWindowVisible(hwnd))ShowWindow(hwnd,SW_SHOWNOACTIVATE);
                if(resetAnimation.exchange(false)){start=previous=modeStart=clockPrevious=Clock::now();first=true;lastMode=-1;flow=reveal=presence=phaseClock=0;level=.18f;thinking=.12f;}

                if(latency){HANDLE events[]={stop,latency};if(WaitForMultipleObjects(2,events,FALSE,1000)==WAIT_OBJECT_0)break;}
                MSG msg;while(PeekMessageW(&msg,nullptr,0,0,PM_REMOVE)){TranslateMessage(&msg);DispatchMessageW(&msg);}
                auto now=Clock::now();std::array<float,96> p;{std::lock_guard lock(mutex);p=settings;}
                const auto dt=std::clamp(std::chrono::duration<float>(now-clockPrevious).count(),0.f,.1f);clockPrevious=now;
                level+=( (p[45]>.5f?.31f:.18f)-level)*(1-std::exp(-dt/.24f));
                thinking+=( (p[45]>.5f?.30f:.12f)-thinking)*(1-std::exp(-dt/.32f));
                if(p[23]<.5f){phaseClock+=dt*(.55f+1.5f*level+.9f*thinking);flow+=dt*(.55f+1.5f*level+.9f*thinking)*(.045f+.10f*thinking)*p[36];}
                reveal=std::min(1.3f,reveal+dt*(1.3f-reveal*.8f)*2.4f);
                const auto tau=p[20]>presence?.16f:std::max(.03f,p[42]/4.6f);
                presence+=(p[20]-presence)*(1-std::exp(-dt/tau));
                p[48]=std::chrono::duration<float>(now-start).count();p[49]=flow;p[50]=reveal;p[51]=presence;
                p[52]=level;p[53]=thinking;p[54]=phaseClock;
                if(p[84]>.5f){LARGE_INTEGER tick,freq;QueryPerformanceCounter(&tick);QueryPerformanceFrequency(&freq);const auto qpc=static_cast<double>(tick.QuadPart)/freq.QuadPart;p[85]=static_cast<float>(qpc-static_cast<double>(p[88])-p[89]);
                    std::lock_guard lock(mutex);if(stats.burstTimelineId!=static_cast<int>(p[92])){stats.burst0Qpc=stats.burst1Qpc=stats.burst2Qpc=stats.burst3Qpc=stats.burst4Qpc=stats.maxBurstSubmissionDelayMs=0;stats.burstTimelineId=static_cast<int>(p[92]);}
                    double* submitted[]={&stats.burst0Qpc,&stats.burst1Qpc,&stats.burst2Qpc,&stats.burst3Qpc,&stats.burst4Qpc};
                    for(int i=0;i<5;i++)if(p[66+i*4]>0&&p[85]>=p[64+i*4]&&p[85]<p[64+i*4]+p[65+i*4]&&*submitted[i]==0){*submitted[i]=qpc;stats.maxBurstSubmissionDelayMs=std::max(stats.maxBurstSubmissionDelayMs,static_cast<double>(p[85]-p[64+i*4])*1000);}
                }
                if(lastMode!=p[3]){lastMode=p[3];modeStart=now;}
                p[0]=static_cast<float>(width);p[1]=static_cast<float>(height);p[2]=p[23]>.5f?0.f:std::chrono::duration<float>(now-start).count();p[24]=std::chrono::duration<float>(now-modeStart).count();
                {std::lock_guard lock(mutex);if(activationAnchor>=0){LARGE_INTEGER q,f;QueryPerformanceCounter(&q);QueryPerformanceFrequency(&f);p[48]=static_cast<float>(static_cast<double>(q.QuadPart)/f.QuadPart-activationAnchor);}}
                {std::lock_guard lock(mutex);if(validationClock>=0){const auto t=static_cast<float>(validationClock);p[2]=p[24]=p[48]=p[54]=t;p[49]=.071f;p[50]=p[51]=1;p[52]=.18f;p[53]=.12f;}}
                auto& q=queries[queryIndex];
                if(q.pending){D3D11_QUERY_DATA_TIMESTAMP_DISJOINT data{};UINT64 begin=0,end=0;
                    if(context->GetData(q.disjoint.Get(),&data,sizeof(data),D3D11_ASYNC_GETDATA_DONOTFLUSH)==S_OK && !data.Disjoint && context->GetData(q.start.Get(),&begin,sizeof(begin),D3D11_ASYNC_GETDATA_DONOTFLUSH)==S_OK && context->GetData(q.end.Get(),&end,sizeof(end),D3D11_ASYNC_GETDATA_DONOTFLUSH)==S_OK){std::lock_guard lock(mutex);stats.gpuMs=static_cast<double>(end-begin)*1000/static_cast<double>(data.Frequency);}
                }
                context->Begin(q.disjoint.Get());context->End(q.start.Get());
                D3D11_MAPPED_SUBRESOURCE mapped{};check(context->Map(constants.Get(),0,D3D11_MAP_WRITE_DISCARD,0,&mapped));memcpy(mapped.pData,p.data(),384);context->Unmap(constants.Get(),0);
                const float clear[]={0,0,0,0};context->ClearRenderTargetView(view.Get(),clear);auto* rtv=view.Get();context->OMSetRenderTargets(1,&rtv,nullptr);
                D3D11_VIEWPORT vp{0,0,static_cast<float>(width),static_cast<float>(height),0,1};context->RSSetViewports(1,&vp);
                context->IASetPrimitiveTopology(D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);context->VSSetShader(vs.Get(),nullptr,0);context->PSSetShader(ps.Get(),nullptr,0);auto* cb=constants.Get();context->PSSetConstantBuffers(0,1,&cb);context->Draw(3,0);
                context->End(q.end.Get());context->End(q.disjoint.Get());q.pending=true;queryIndex=(queryIndex+1)%queries.size();
                std::wstring path;std::shared_ptr<std::promise<HRESULT>> saved;{std::lock_guard lock(mutex);path.swap(capture);saved.swap(captureDone);}
                if(saved)saved->set_value(save(path));
                auto injected=injectedFailure.exchange(S_OK);
                auto hr=FAILED(injected)?injected:swap->Present(1,0);
                if(hr==DXGI_ERROR_DEVICE_REMOVED||hr==DXGI_ERROR_DEVICE_RESET){if(stats.deviceRestarts>=2)check(hr);if(WaitForSingleObject(stop,500)==WAIT_OBJECT_0)break;release();initialize();{std::lock_guard lock(mutex);stats.deviceRestarts++;}continue;}
                check(hr);totalFrames++;DXGI_FRAME_STATISTICS fs{};auto statistic=swap->GetFrameStatistics(&fs);
                auto end=Clock::now();{std::lock_guard lock(mutex);stats.frames++;stats.elapsed=std::chrono::duration<double>(end-start).count();
                    if(!first){if(intervals.size()==16384)intervals.erase(intervals.begin(),intervals.begin()+8192);intervals.push_back(std::chrono::duration<double,std::milli>(end-previous).count());}first=false;previous=end;
                    stats.statisticsValid=SUCCEEDED(statistic)?1:0;
                    if(SUCCEEDED(statistic)){stats.presentCount=fs.PresentCount;stats.presentRefreshCount=fs.PresentRefreshCount;}
                }
                if(p[22]>0){auto deadline=now+std::chrono::duration_cast<Clock::duration>(std::chrono::duration<double>(1.0/p[22]));auto left=deadline-Clock::now();if(left>Clock::duration::zero()){auto millis=std::chrono::duration_cast<std::chrono::milliseconds>(left).count();WaitForSingleObject(stop,static_cast<DWORD>(std::max<long long>(1,millis)));}}
            }
        }catch(Failure f){failure=f.code;if(!announced)ready.set_value(f.code);}catch(...){failure=E_FAIL;if(!announced)ready.set_value(E_FAIL);}
        {std::lock_guard lock(mutex);if(captureDone){captureDone->set_value(E_FAIL);captureDone.reset();}}
        release();if(hwnd)DestroyWindow(hwnd);if(counted)liveSurfaces--;CoUninitialize();
    }
};
extern "C" {
__declspec(dllexport) void spectral_visible(void* pointer,int visible){if(!pointer)return;auto* r=static_cast<Renderer*>(pointer);if(visible){{std::lock_guard lock(r->mutex);r->activationAnchor=-1;}r->resetAnimation=true;}r->visible=visible!=0;SetEvent(r->changed);}

__declspec(dllexport) void spectral_inject_failure(void* pointer,HRESULT code){if(pointer)static_cast<Renderer*>(pointer)->injectedFailure=code;}
__declspec(dllexport) HRESULT spectral_create(int x,int y,int width,int height,const wchar_t* shader,void** output){
    if(!output||!shader||width<1||height<1)return E_INVALIDARG;*output=nullptr;
    try{auto r=std::make_unique<Renderer>(x,y,width,height,shader);std::promise<HRESULT> ready;auto future=ready.get_future();r->worker=std::thread(&Renderer::run,r.get(),std::move(ready));auto hr=future.get();if(FAILED(hr))return hr;*output=r.release();return S_OK;}catch(...){return E_FAIL;}
}
__declspec(dllexport) int spectral_abi(){return 96;}
// Explicit deterministic developer verification. Never called by production flows.
__declspec(dllexport) void spectral_validation_clock(void* pointer,double seconds){if(!pointer)return;auto* r=static_cast<Renderer*>(pointer);std::lock_guard lock(r->mutex);r->validationClock=seconds;}
__declspec(dllexport) void spectral_activation_anchor(void* pointer,double qpc){if(!pointer)return;auto* r=static_cast<Renderer*>(pointer);std::lock_guard lock(r->mutex);r->activationAnchor=qpc;}
__declspec(dllexport) void spectral_set(void* pointer,const float* parameters){if(!pointer||!parameters)return;auto* r=static_cast<Renderer*>(pointer);std::lock_guard lock(r->mutex);memcpy(r->settings.data(),parameters,384);}
__declspec(dllexport) HRESULT spectral_metrics(void* pointer,Metrics* output){if(!pointer||!output)return E_INVALIDARG;auto* r=static_cast<Renderer*>(pointer);std::lock_guard lock(r->mutex);*output=r->stats;if(!r->intervals.empty()){auto sorted=r->intervals;std::sort(sorted.begin(),sorted.end());double sum=0;for(auto t:sorted)sum+=t;output->meanMs=sum/static_cast<double>(sorted.size());output->p50Ms=sorted[static_cast<size_t>(static_cast<double>(sorted.size()-1)*.50)];output->p99Ms=sorted[static_cast<size_t>(static_cast<double>(sorted.size()-1)*.99)];output->p95Ms=sorted[static_cast<size_t>(static_cast<double>(sorted.size()-1)*.95)];}return r->failure.load();}
__declspec(dllexport) int spectral_intervals(void* pointer,double* output,int capacity){if(!pointer||!output||capacity<1)return 0;auto* r=static_cast<Renderer*>(pointer);std::lock_guard lock(r->mutex);auto count=std::min(static_cast<size_t>(capacity),r->intervals.size());std::copy_n(r->intervals.begin(),count,output);return static_cast<int>(count);}
__declspec(dllexport) HRESULT spectral_capture(void* pointer,const wchar_t* path){if(!pointer||!path)return E_INVALIDARG;auto* r=static_cast<Renderer*>(pointer);auto done=std::make_shared<std::promise<HRESULT>>();auto future=done->get_future();{std::lock_guard lock(r->mutex);if(r->captureDone)return E_PENDING;r->capture=path;r->captureDone=done;}if(future.wait_for(std::chrono::seconds(5))!=std::future_status::ready)return HRESULT_FROM_WIN32(WAIT_TIMEOUT);return future.get();}
__declspec(dllexport) unsigned long long spectral_frames(){return totalFrames.load();}
__declspec(dllexport) void spectral_raise(void* pointer){if(pointer){auto* r=static_cast<Renderer*>(pointer);SetWindowPos(r->hwnd,HWND_TOPMOST,0,0,0,0,SWP_NOMOVE|SWP_NOSIZE|SWP_NOACTIVATE);}}
__declspec(dllexport) int spectral_live(){return liveSurfaces.load();}
__declspec(dllexport) void spectral_destroy(void* pointer){delete static_cast<Renderer*>(pointer);}
}
