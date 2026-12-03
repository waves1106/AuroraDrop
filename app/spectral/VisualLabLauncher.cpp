// SPDX-License-Identifier: GPL-2.0-only
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <string>
// This dedicated entry always enters the preview branch before service/radio startup.
int WINAPI wWinMain(HINSTANCE,HINSTANCE,PWSTR arguments,int) {
    std::wstring path(32768,L'\0');const auto length=GetModuleFileNameW(nullptr,path.data(),static_cast<DWORD>(path.size()));
    if(length==0 || length>=path.size())return 1;
    path.resize(length);auto directory=path.substr(0,path.find_last_of(L"\\/"));auto exe=directory+L"\\nekodrop.exe";
    auto command=L"\""+exe+L"\" --aurora-preview "+arguments;
    STARTUPINFOW startup{};startup.cb=sizeof(startup);PROCESS_INFORMATION process{};
    if(!CreateProcessW(exe.c_str(),command.data(),nullptr,nullptr,FALSE,0,nullptr,directory.c_str(),&startup,&process)) {
        MessageBoxW(nullptr,L"无法启动原生视觉实验室。请保留完整构建目录，与 nekodrop.exe、AuroraSpectral.dll 和 Shader 一起运行。",L"AuroraDrop Visual Lab",MB_OK|MB_ICONERROR);return 1;
    }
    CloseHandle(process.hThread);CloseHandle(process.hProcess);return 0;
}
