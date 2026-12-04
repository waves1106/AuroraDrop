// SPDX-License-Identifier: GPL-2.0-only
// Bounded icon decoding; OpenJPEG 2.5.4 retains its BSD-2-Clause license.
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <icm.h>
#include <openjpeg.h>
#include <algorithm>
#include <cstdint>
#include <cstring>
#include <memory>
#include <new>
extern "C" {
#include "color.h"
}
struct Input { const uint8_t* data; size_t size; size_t position; };
static OPJ_SIZE_T readBytes(void* output,OPJ_SIZE_T count,void* context) {
 auto& in=*static_cast<Input*>(context);auto n=std::min<size_t>(count,in.size-in.position);
 if(!n)return static_cast<OPJ_SIZE_T>(-1);std::memcpy(output,in.data+in.position,n);in.position+=n;return n;
}
static OPJ_OFF_T skipBytes(OPJ_OFF_T count,void* context) {
 auto& in=*static_cast<Input*>(context);if(count<0||static_cast<uint64_t>(count)>in.size-in.position)return -1;
 in.position+=static_cast<size_t>(count);return count;
}
static OPJ_BOOL seekBytes(OPJ_OFF_T position,void* context) {
 auto& in=*static_cast<Input*>(context);if(position<0||static_cast<uint64_t>(position)>in.size)return OPJ_FALSE;
 in.position=static_cast<size_t>(position);return OPJ_TRUE;
}
static void quiet(const char*,void*){}
static uint32_t big32(const uint8_t* p){return (uint32_t(p[0])<<24)|(uint32_t(p[1])<<16)|(uint32_t(p[2])<<8)|p[3];}
static bool boundedHeader(const uint8_t* data,size_t size,bool container){
 if(container){
  size_t offset=0;bool found=false;
  while(size-offset>=8){
   uint64_t length=big32(data+offset);size_t header=8;
   if(length==1){if(size-offset<16)return false;length=(uint64_t(big32(data+offset+8))<<32)|big32(data+offset+12);header=16;}
   else if(!length)length=size-offset;
   if(length<header||length>size-offset)return false;
   if(big32(data+offset+4)==0x6a703263){data+=offset+header;size=static_cast<size_t>(length)-header;found=true;break;}
   offset+=static_cast<size_t>(length);
  }
  if(!found)return false;
 }
 if(size<42||data[0]!=0xff||data[1]!=0x4f||data[2]!=0xff||data[3]!=0x51)return false;
 auto x=big32(data+8),y=big32(data+12),ox=big32(data+16),oy=big32(data+20),tw=big32(data+24),th=big32(data+28);
 auto comps=(uint32_t(data[40])<<8)|data[41];
 if(!x||!y||x>4096||y>4096||ox>=x||oy>=y||!tw||!th||!comps||comps>4||size<42+3*comps)return false;
 // Cap tile-grid bookkeeping before OpenJPEG allocates header structures.
 auto tx=big32(data+32),ty=big32(data+36);if(tx>ox||ty>oy)return false;
 if(((uint64_t(x)-tx+tw-1)/tw)*((uint64_t(y)-ty+th-1)/th)>4096)return false;
 return true;
}
static bool applyProfile(opj_image_t* image,uint8_t* pixels,uint32_t w,uint32_t h,bool gray){
 if(!image->icc_profile_len)return true;
 PROFILE source{PROFILE_MEMBUFFER,image->icc_profile_buf,image->icc_profile_len};
 auto input=OpenColorProfileW(&source,PROFILE_READ,FILE_SHARE_READ,OPEN_EXISTING);if(!input)return false;
 wchar_t path[MAX_PATH];DWORD count=MAX_PATH;HPROFILE output=nullptr;HTRANSFORM transform=nullptr;bool success=false;
 if(GetStandardColorSpaceProfileW(nullptr,LCS_sRGB,path,&count)){
  PROFILE destination{PROFILE_FILENAME,path,static_cast<DWORD>((wcslen(path)+1)*sizeof(wchar_t))};
  output=OpenColorProfileW(&destination,PROFILE_READ,FILE_SHARE_READ,OPEN_EXISTING);
  if(output){
   // An identical sRGB profile needs no transform (CMM LUT interpolation can
   // otherwise introduce rounding even for an identity mapping).
   DWORD bytes=0;GetColorProfileFromHandle(output,nullptr,&bytes);
   if(bytes==image->icc_profile_len){
    auto profile=std::unique_ptr<uint8_t[]>(new(std::nothrow) uint8_t[bytes]);
    if(profile&&GetColorProfileFromHandle(output,profile.get(),&bytes)&&!std::memcmp(profile.get(),image->icc_profile_buf,bytes)){CloseColorProfile(output);CloseColorProfile(input);return true;}
   }
   HPROFILE profiles[]={input,output};DWORD intents[]={INTENT_PERCEPTUAL,INTENT_PERCEPTUAL};transform=CreateMultiProfileTransform(profiles,2,intents,2,BEST_MODE,0);
  }
 }
 if(transform){
  auto converted=std::unique_ptr<uint8_t[]>(new(std::nothrow) uint8_t[static_cast<size_t>(w)*h*4]);
  auto mono=std::unique_ptr<uint8_t[]>(gray?new(std::nothrow) uint8_t[static_cast<size_t>(w)*h]:nullptr);
  if(converted&&(!gray||mono)){
   if(gray)for(size_t i=0;i<static_cast<size_t>(w)*h;i++)mono[i]=pixels[i*4];
   success=TranslateBitmapBits(transform,gray?mono.get():pixels,gray?BM_GRAY:BM_xRGBQUADS,w,h,gray?w:w*4,converted.get(),BM_xRGBQUADS,w*4,nullptr,0)!=FALSE;
   if(success)for(size_t i=0;i<static_cast<size_t>(w)*h;i++)std::memcpy(pixels+i*4,converted.get()+i*4,3);
  }
 }
 if(transform)DeleteColorTransform(transform);if(output)CloseColorProfile(output);CloseColorProfile(input);return success;
}
extern "C" __declspec(dllexport) void __cdecl aurora_jp2_free(void* pixels){delete[] static_cast<uint8_t*>(pixels);}
extern "C" __declspec(dllexport) int __cdecl aurora_jp2_decode(const uint8_t* data,size_t size,void** pixels,uint32_t* width,uint32_t* height) {
 if(!pixels||!width||!height)return -1;*pixels=nullptr;*width=0;*height=0;
 if(!data||size<12||size>16*1024*1024)return -1;
 const uint8_t jp2[]={0,0,0,12,'j','P',' ',' ',13,10,135,10};
 bool container=!std::memcmp(data,jp2,sizeof(jp2));if(!container&&(data[0]!=0xff||data[1]!=0x4f))return -1;
 if(!boundedHeader(data,size,container))return -4;
 Input input{data,size,0};
 std::unique_ptr<opj_stream_t,decltype(&opj_stream_destroy)> stream(opj_stream_create(65536,OPJ_TRUE),opj_stream_destroy);
 std::unique_ptr<opj_codec_t,decltype(&opj_destroy_codec)> codec(opj_create_decompress(container?OPJ_CODEC_JP2:OPJ_CODEC_J2K),opj_destroy_codec);
 if(!stream||!codec)return -2;
 opj_set_error_handler(codec.get(),quiet,nullptr);opj_set_warning_handler(codec.get(),quiet,nullptr);opj_set_info_handler(codec.get(),quiet,nullptr);
 opj_stream_set_user_data(stream.get(),&input,nullptr);opj_stream_set_user_data_length(stream.get(),size);
 opj_stream_set_read_function(stream.get(),readBytes);opj_stream_set_skip_function(stream.get(),skipBytes);opj_stream_set_seek_function(stream.get(),seekBytes);
 opj_dparameters_t parameters{};opj_set_default_decoder_parameters(&parameters);
 if(!opj_setup_decoder(codec.get(),&parameters))return -3;
 opj_image_t* raw=nullptr;auto header=opj_read_header(stream.get(),codec.get(),&raw);
 std::unique_ptr<opj_image_t,decltype(&opj_image_destroy)> image(raw,opj_image_destroy);
 if(!header||!image)return -3;
 const uint32_t w=image->x1-image->x0,h=image->y1-image->y0;
 if(!w||!h||w>4096||h>4096||image->numcomps<1||image->numcomps>4)return -4;
 // Reject oversized component allocation declarations before entropy decoding.
 for(uint32_t c=0;c<image->numcomps;c++){auto& p=image->comps[c];if(!p.w||!p.h||p.w>4096||p.h>4096||!p.prec||p.prec>16)return -4;}
 if(!opj_decode(codec.get(),stream.get(),image.get())||!opj_end_decompress(codec.get(),stream.get()))return -3;
 if(image->color_space==OPJ_CLRSPC_SYCC)color_sycc_to_rgb(image.get());
 if(image->color_space==OPJ_CLRSPC_CMYK)color_cmyk_to_rgb(image.get());
 if(image->color_space==OPJ_CLRSPC_EYCC)color_esycc_to_rgb(image.get());
 if(image->color_space==OPJ_CLRSPC_SYCC||image->color_space==OPJ_CLRSPC_CMYK||image->color_space==OPJ_CLRSPC_EYCC)return -4;
 const bool gray=image->numcomps<=2;const auto colors=gray?1u:3u;
 if(image->numcomps<colors||image->numcomps>colors+1)return -4;
 for(uint32_t c=0;c<image->numcomps;c++){auto& p=image->comps[c];if(!p.data||p.w!=w||p.h!=h||p.dx!=1||p.dy!=1||!p.prec||p.prec>16)return -4;}
 auto result=std::unique_ptr<uint8_t[]>(new(std::nothrow) uint8_t[static_cast<size_t>(w)*h*4]);if(!result)return -2;
 auto sample=[&](uint32_t component,size_t i){const auto& p=image->comps[component];int64_t value=p.data[i];if(p.sgnd)value+=int64_t(1)<<(p.prec-1);const int64_t maximum=(int64_t(1)<<p.prec)-1;return static_cast<uint8_t>((std::clamp<int64_t>(value,0,maximum)*255+maximum/2)/maximum);};
 for(size_t i=0;i<static_cast<size_t>(w)*h;i++){
  result[i*4]=sample(gray?0:2,i);result[i*4+1]=sample(gray?0:1,i);result[i*4+2]=sample(0,i);
  result[i*4+3]=image->numcomps>colors?sample(colors,i):255;
 }
 if(!applyProfile(image.get(),result.get(),w,h,gray))return -5;
 *width=w;*height=h;*pixels=result.release();return 0;
}
