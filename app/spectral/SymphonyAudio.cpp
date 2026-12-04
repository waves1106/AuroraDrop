// SPDX-License-Identifier: GPL-2.0-only
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <mfapi.h>
#include <mfidl.h>
#include <mfreadwrite.h>
#include <wrl/client.h>
#include <cmath>
#include <algorithm>
using Microsoft::WRL::ComPtr;
extern "C" __declspec(dllexport) HRESULT __cdecl spectral_analyze_audio(const wchar_t* path,double* rms,int capacity,int* count,int* rate,double* duration){
    if(!path||!rms||capacity<1||!count||!rate||!duration)return E_INVALIDARG;
    *count=0;*duration=0;*rate=0;
    const auto init=CoInitializeEx(nullptr,COINIT_MULTITHREADED);if(FAILED(init)&&init!=RPC_E_CHANGED_MODE)return init;
    auto hr=MFStartup(MF_VERSION,MFSTARTUP_LITE);
    if(SUCCEEDED(hr)){
        {
        ComPtr<IMFSourceReader> reader;hr=MFCreateSourceReaderFromURL(path,nullptr,&reader);
        ComPtr<IMFMediaType> requested,current;
        if(SUCCEEDED(hr))hr=reader->SetStreamSelection(static_cast<DWORD>(MF_SOURCE_READER_ALL_STREAMS),FALSE);
        if(SUCCEEDED(hr))hr=reader->SetStreamSelection(static_cast<DWORD>(MF_SOURCE_READER_FIRST_AUDIO_STREAM),TRUE);
        if(SUCCEEDED(hr))hr=MFCreateMediaType(&requested);
        if(SUCCEEDED(hr))hr=requested->SetGUID(MF_MT_MAJOR_TYPE,MFMediaType_Audio);
        if(SUCCEEDED(hr))hr=requested->SetGUID(MF_MT_SUBTYPE,MFAudioFormat_Float);
        if(SUCCEEDED(hr))hr=reader->SetCurrentMediaType(static_cast<DWORD>(MF_SOURCE_READER_FIRST_AUDIO_STREAM),nullptr,requested.Get());
        if(SUCCEEDED(hr))hr=reader->GetCurrentMediaType(static_cast<DWORD>(MF_SOURCE_READER_FIRST_AUDIO_STREAM),&current);
        UINT32 sr=0,channels=0;
        if(SUCCEEDED(hr))hr=current->GetUINT32(MF_MT_AUDIO_SAMPLES_PER_SECOND,&sr);
        if(SUCCEEDED(hr))hr=current->GetUINT32(MF_MT_AUDIO_NUM_CHANNELS,&channels);
        if(SUCCEEDED(hr)&&(sr<8000||channels==0||channels>32))hr=E_INVALIDARG;
        unsigned long long frames=0;int inBin=0;double sum=0;
        while(SUCCEEDED(hr)&&*count<capacity){
            DWORD flags=0;LONGLONG stamp=0;ComPtr<IMFSample> sample;
            hr=reader->ReadSample(static_cast<DWORD>(MF_SOURCE_READER_FIRST_AUDIO_STREAM),0,nullptr,&flags,&stamp,&sample);
            if(FAILED(hr))break;
            if(sample){ComPtr<IMFMediaBuffer> buffer;hr=sample->ConvertToContiguousBuffer(&buffer);BYTE* data=nullptr;DWORD size=0;
                if(SUCCEEDED(hr))hr=buffer->Lock(&data,nullptr,&size);
                if(SUCCEEDED(hr)){auto input=reinterpret_cast<const float*>(data);const auto n=size/(sizeof(float)*channels);
                    for(size_t i=0;i<n&&*count<capacity;i++){
                        double value=0;for(UINT32 c=0;c<channels;c++)value+=input[i*channels+c];value/=channels;
                        if(!std::isfinite(value))value=0;
                        sum+=value*value;frames++;inBin++;if(frames*100>=(static_cast<unsigned long long>(*count)+1)*sr){rms[(*count)++]=std::sqrt(sum/inBin);sum=0;inBin=0;}
                    }buffer->Unlock();}
            }
            if(flags&MF_SOURCE_READERF_ENDOFSTREAM)break;
            if(flags&MF_SOURCE_READERF_ERROR){hr=E_FAIL;break;}
        }
        if(inBin>0&&*count<capacity)rms[(*count)++]=std::sqrt(sum/inBin);
        *rate=static_cast<int>(sr);*duration=sr?static_cast<double>(frames)/sr:0;
        }
        MFShutdown();
    }
    if(SUCCEEDED(init))CoUninitialize();return hr;
}
