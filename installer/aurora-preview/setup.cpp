// SPDX-License-Identifier: GPL-2.0-only
#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <string>
#include <objbase.h>
int WINAPI wWinMain(HINSTANCE instance,HINSTANCE,PWSTR,int) {
    if(MessageBoxW(nullptr,L"安装 AuroraDrop 原生 UI 开发者预览。\n不安装服务、驱动、证书或右键扩展，不接管网卡。\n此包不是已完成真机验收的完整安装版本。\n文件将安装到独立的用户目录，是否继续？",L"AuroraDrop v1.0.0-dev · Preview",MB_YESNO|MB_ICONINFORMATION)!=IDYES)return 0;
    auto resource=FindResourceW(instance,MAKEINTRESOURCEW(101),RT_RCDATA);
    if(!resource)return 1;
    auto data=LoadResource(instance,resource);auto length=SizeofResource(instance,resource);
    GUID id{};CoCreateGuid(&id);wchar_t guid[40]{};StringFromGUID2(id,guid,40);
    wchar_t temp[MAX_PATH]{};GetTempPathW(MAX_PATH,temp);
    auto archive=std::wstring(temp)+L"AuroraDrop-preview-"+guid+L".zip";
    auto file=CreateFileW(archive.c_str(),GENERIC_WRITE,0,nullptr,CREATE_NEW,FILE_ATTRIBUTE_NORMAL,nullptr);
    if(file==INVALID_HANDLE_VALUE)return 2;
    DWORD written{};auto ok=WriteFile(file,LockResource(data),length,&written,nullptr);CloseHandle(file);
    if(!ok||written!=length)return 3;
    SetEnvironmentVariableW(L"AURORADROP_PREVIEW_ARCHIVE",archive.c_str());
    // Fixed script; all filesystem paths come from environment values, never command interpolation.
    std::wstring script=LR"($ErrorActionPreference='Stop'; $dest=Join-Path $env:LOCALAPPDATA ('AuroraDrop-Preview\'+[guid]::NewGuid().ToString('N')); New-Item -ItemType Directory -Path $dest | Out-Null; Expand-Archive -LiteralPath $env:AURORADROP_PREVIEW_ARCHIVE -DestinationPath $dest; $menu=Join-Path ([Environment]::GetFolderPath('Programs')) ('AuroraDrop Preview '+[IO.Path]::GetFileName($dest)); New-Item -ItemType Directory -Path $menu | Out-Null; $shell=New-Object -ComObject WScript.Shell; $link=$shell.CreateShortcut((Join-Path $menu 'AuroraDrop UI Preview.lnk')); $link.TargetPath=Join-Path $dest 'nekodrop.exe'; $link.Arguments='--aurora-preview'; $link.WorkingDirectory=$dest; $link.Save(); Write-Output $dest | Out-File (Join-Path $dest 'installation-path.txt'); Start-Process -FilePath (Join-Path $dest 'nekodrop.exe') -ArgumentList '--aurora-preview')";
    // Base64 encode UTF-16 for PowerShell's -EncodedCommand.
    static constexpr wchar_t chars[]=L"ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";
    auto bytes=reinterpret_cast<const unsigned char*>(script.data());size_t size=script.size()*sizeof(wchar_t);std::wstring encoded;
    for(size_t i=0;i<size;i+=3){unsigned v=unsigned(bytes[i])<<16;if(i+1<size)v|=unsigned(bytes[i+1])<<8;if(i+2<size)v|=bytes[i+2];encoded+=chars[(v>>18)&63];encoded+=chars[(v>>12)&63];encoded+=i+1<size?chars[(v>>6)&63]:L'=';encoded+=i+2<size?chars[v&63]:L'=';}
    std::wstring command=L"powershell.exe -NoProfile -NonInteractive -EncodedCommand "+encoded;
    STARTUPINFOW startup{};startup.cb=sizeof(startup);PROCESS_INFORMATION process{};
    if(!CreateProcessW(nullptr,command.data(),nullptr,nullptr,FALSE,CREATE_NO_WINDOW,nullptr,nullptr,&startup,&process))return 4;
    WaitForSingleObject(process.hProcess,INFINITE);DWORD result{};GetExitCodeProcess(process.hProcess,&result);CloseHandle(process.hProcess);CloseHandle(process.hThread);
    if(result)MessageBoxW(nullptr,L"预览安装失败，原始压缩包保留在临时目录，可手动解压。",L"AuroraDrop",MB_OK|MB_ICONERROR);
    return static_cast<int>(result);
}
