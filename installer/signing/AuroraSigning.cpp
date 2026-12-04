// SPDX-License-Identifier: GPL-2.0-only
// Windows system APIs only. No SDK signing DLL is loaded from the application.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <wincrypt.h>
#include <wintrust.h>
#include <softpub.h>
#include <mscat.h>
#include <cstring>
#include <cwchar>
#include <vector>
#include <objbase.h>
#include <memory>

struct SignFile { DWORD size; LPCWSTR path; HANDLE file; };
struct SignSubject { DWORD size; DWORD* index; DWORD choice; SignFile* file; };
struct SignStore { DWORD size; PCCERT_CONTEXT certificate; DWORD policy; HCERTSTORE store; };
struct SignCertificate { DWORD size; DWORD choice; SignStore* store; HWND window; };
struct SignSignature { DWORD size; ALG_ID hash; DWORD attributes; void* authcode; PCRYPT_ATTRIBUTES authenticated; PCRYPT_ATTRIBUTES unauthenticated; };
using SignEx3 = HRESULT (WINAPI*)(DWORD, SignSubject*, SignCertificate*, SignSignature*, void*, DWORD, PCSTR, PCWSTR, PCRYPT_ATTRIBUTES, void*, void**, PCERT_STRONG_SIGN_PARA, void*, void*);
struct Ex2Params { DWORD flags; SignSubject* subject; SignCertificate* certificate; SignSignature* signature; void* provider; DWORD timestampFlags; PCSTR algorithm; PCWSTR timestamp; PCRYPT_ATTRIBUTES attributes; void* sipData; void** context; void* policy; void* reserved; };
struct AppxClient { Ex2Params* parameters; IUnknown* state; };
using SignEx2=HRESULT (WINAPI*)(DWORD, SignSubject*, SignCertificate*, SignSignature*, void*, DWORD, PCSTR, PCWSTR, PCRYPT_ATTRIBUTES, void*, void**, void*, void*);
using FreeContext = HRESULT (WINAPI*)(void*);
template<class T> static T load(HMODULE module,const char* name){auto p=GetProcAddress(module,name);T fn=nullptr;static_assert(sizeof(fn)==sizeof(p));std::memcpy(&fn,&p,sizeof(fn));return fn;}
static HRESULT error(){auto e=GetLastError();return HRESULT_FROM_WIN32(e?e:ERROR_INVALID_DATA);}
static HMODULE systemSigner(){
 wchar_t path[MAX_PATH];auto length=GetSystemDirectoryW(path,MAX_PATH);
 if(!length||length>=MAX_PATH-14){SetLastError(ERROR_INSUFFICIENT_BUFFER);return nullptr;}
 wcscat_s(path,L"\\mssign32.dll");return LoadLibraryExW(path,nullptr,LOAD_LIBRARY_SEARCH_SYSTEM32);
}
extern "C" __declspec(dllexport) int __cdecl aurora_signing_abi(){return 1;}
extern "C" __declspec(dllexport) HRESULT __cdecl aurora_signing_probe(wchar_t* path,DWORD count){
 auto module=systemSigner();if(!module)return error();
 auto fn=load<SignEx3>(module,"SignerSignEx3");auto fn2=load<SignEx2>(module,"SignerSignEx2");auto hr=fn&&fn2?S_OK:HRESULT_FROM_WIN32(ERROR_PROC_NOT_FOUND);
 if(path&&count){auto n=GetModuleFileNameW(module,path,count);if(!n||n>=count)hr=HRESULT_FROM_WIN32(ERROR_INSUFFICIENT_BUFFER);}FreeLibrary(module);return hr;
}
extern "C" __declspec(dllexport) HRESULT __cdecl aurora_sign_file(LPCWSTR path,PCCERT_CONTEXT certificate){
 if(!path||!certificate)return E_INVALIDARG;auto ext=wcsrchr(path,L'.');if(!ext||(_wcsicmp(ext,L".dll")&&_wcsicmp(ext,L".cat")&&_wcsicmp(ext,L".msix")))return E_INVALIDARG;
 auto module=systemSigner();if(!module)return error();
 auto sign=load<SignEx3>(module,"SignerSignEx3");auto release=load<FreeContext>(module,"SignerFreeSignerContext");
 if(!sign||!release){FreeLibrary(module);return HRESULT_FROM_WIN32(ERROR_PROC_NOT_FOUND);}
 DWORD index=0;SignFile file{sizeof(SignFile),path,nullptr};SignSubject subject{sizeof(SignSubject),&index,1,&file};
 SignStore store{sizeof(SignStore),certificate,2,nullptr};SignCertificate cert{sizeof(SignCertificate),2,&store,nullptr};
 SignSignature signature{sizeof(SignSignature),CALG_SHA_256,0,nullptr,nullptr,nullptr};void* context=nullptr;
 HRESULT hr;
 if(!_wcsicmp(ext,L".msix")){
  auto initialize=CoInitializeEx(nullptr,COINIT_MULTITHREADED);auto sign2=load<SignEx2>(module,"SignerSignEx2");
  if(FAILED(initialize)&&initialize!=RPC_E_CHANGED_MODE){FreeLibrary(module);return initialize;}
  Ex2Params params{};params.flags=0x10;params.subject=&subject;params.certificate=&cert;params.signature=&signature;params.context=&context;
  AppxClient client{&params,nullptr};params.sipData=&client;
  hr=sign2?sign2(params.flags,params.subject,params.certificate,params.signature,nullptr,0,nullptr,nullptr,nullptr,&client,&context,nullptr,nullptr):E_NOTIMPL;
  if(client.state)client.state->Release();if(SUCCEEDED(initialize))CoUninitialize();
 }else hr=sign(0,&subject,&cert,&signature,nullptr,0,nullptr,nullptr,nullptr,nullptr,&context,nullptr,nullptr,nullptr);
 if(context)release(context);FreeLibrary(module);return hr;
}
extern "C" __declspec(dllexport) HRESULT __cdecl aurora_verify_signature(LPCWSTR path,PCCERT_CONTEXT expected){
 if(!path)return E_INVALIDARG;
 HCERTSTORE store=nullptr;HCRYPTMSG message=nullptr;DWORD encoding=0,content=0,format=0;
 if(!CryptQueryObject(CERT_QUERY_OBJECT_FILE,path,CERT_QUERY_CONTENT_FLAG_PKCS7_SIGNED|CERT_QUERY_CONTENT_FLAG_PKCS7_SIGNED_EMBED,CERT_QUERY_FORMAT_FLAG_BINARY,0,&encoding,&content,&format,&store,&message,nullptr))return error();
 DWORD size=0;HRESULT hr=S_OK;PCCERT_CONTEXT signer=nullptr;
 if(!CryptMsgGetParam(message,CMSG_SIGNER_INFO_PARAM,0,nullptr,&size))hr=error();
 if(SUCCEEDED(hr)&&(size>16*1024*1024||size<sizeof(CMSG_SIGNER_INFO)))hr=HRESULT_FROM_WIN32(ERROR_INVALID_DATA);
 std::unique_ptr<BYTE[]> data;if(SUCCEEDED(hr)){data.reset(new(std::nothrow) BYTE[size]);if(!data)hr=E_OUTOFMEMORY;}
 if(SUCCEEDED(hr)&&!CryptMsgGetParam(message,CMSG_SIGNER_INFO_PARAM,0,data.get(),&size))hr=error();
 if(SUCCEEDED(hr)){
  auto info=reinterpret_cast<CMSG_SIGNER_INFO*>(data.get());CERT_INFO match{};match.Issuer=info->Issuer;match.SerialNumber=info->SerialNumber;
  signer=CertFindCertificateInStore(store,encoding,0,CERT_FIND_SUBJECT_CERT,&match,nullptr);if(!signer)hr=error();
  if(signer&&expected&&(signer->cbCertEncoded!=expected->cbCertEncoded||std::memcmp(signer->pbCertEncoded,expected->pbCertEncoded,expected->cbCertEncoded)))hr=TRUST_E_SUBJECT_NOT_TRUSTED;
  if(SUCCEEDED(hr)&&!CryptMsgControl(message,0,CMSG_CTRL_VERIFY_SIGNATURE,signer->pCertInfo))hr=error();
 }
 if(signer)CertFreeCertificateContext(signer);if(message)CryptMsgClose(message);if(store)CertCloseStore(store,0);if(FAILED(hr))return hr;
 WINTRUST_FILE_INFO file{};file.cbStruct=sizeof(file);file.pcwszFilePath=path;
 WINTRUST_DATA trust{};trust.cbStruct=sizeof(trust);trust.dwUIChoice=WTD_UI_NONE;trust.fdwRevocationChecks=WTD_REVOKE_NONE;
 trust.dwUnionChoice=WTD_CHOICE_FILE;trust.pFile=&file;trust.dwStateAction=WTD_STATEACTION_VERIFY;trust.dwProvFlags=WTD_CACHE_ONLY_URL_RETRIEVAL;
 GUID action=WINTRUST_ACTION_GENERIC_VERIFY_V2;hr=WinVerifyTrust(nullptr,&action,&trust);trust.dwStateAction=WTD_STATEACTION_CLOSE;WinVerifyTrust(nullptr,&action,&trust);return hr;
}
extern "C" __declspec(dllexport) HRESULT __cdecl aurora_catalog_contains(LPCWSTR catalog,LPCWSTR file){
 if(!catalog||!file)return E_INVALIDARG;
 HCATADMIN admin=nullptr;GUID action=DRIVER_ACTION_VERIFY;
 if(!CryptCATAdminAcquireContext2(&admin,&action,BCRYPT_SHA256_ALGORITHM,nullptr,0))return error();
 HANDLE input=CreateFileW(file,GENERIC_READ,FILE_SHARE_READ,nullptr,OPEN_EXISTING,FILE_ATTRIBUTE_NORMAL,nullptr);if(input==INVALID_HANDLE_VALUE){auto hr=error();CryptCATAdminReleaseContext(admin,0);return hr;}
 DWORD size=0;BOOL ok=CryptCATAdminCalcHashFromFileHandle2(admin,input,&size,nullptr,0);BYTE hash[64]{};
 if(ok&&(size==0||size>sizeof(hash))){ok=FALSE;SetLastError(ERROR_INVALID_DATA);}
 if(ok)ok=CryptCATAdminCalcHashFromFileHandle2(admin,input,&size,hash,0);auto hr=ok?S_OK:error();CloseHandle(input);
 if(SUCCEEDED(hr)){
  auto cat=CryptCATOpen(const_cast<wchar_t*>(catalog),CRYPTCAT_OPEN_EXISTING,0,0,0);if(cat==INVALID_HANDLE_VALUE)hr=error();else{
   bool found=false;CRYPTCATMEMBER* member=nullptr;
   while((member=CryptCATEnumerateMember(cat,member))){if(member->pIndirectData&&member->pIndirectData->Digest.cbData==size&&!std::memcmp(member->pIndirectData->Digest.pbData,hash,size)){found=true;break;}}
   if(!found)hr=TRUST_E_BAD_DIGEST;CryptCATClose(cat);
  }
 }
 CryptCATAdminReleaseContext(admin,0);return hr;
}
