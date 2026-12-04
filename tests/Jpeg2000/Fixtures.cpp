// SPDX-License-Identifier: GPL-2.0-only
#include <openjpeg.h>
#include <string>
#include <fstream>
#include <vector>
#include <stdexcept>
int main(int argc,char** argv){
 if(argc!=2)return 2;const std::string dir=argv[1];
 struct Case{const char* name;unsigned components,precision;bool signedSamples,raw;};
 const Case cases[]={{"rgb",3,8,false,false},{"rgba",4,8,false,false},{"gray",1,8,false,false},{"gray-alpha",2,8,false,false},{"rgb16",3,16,false,false},{"signed16",3,16,true,false},{"raw",3,8,false,true}};
 for(const auto& item:cases){
  constexpr unsigned w=64,h=32;opj_image_cmptparm_t components[4]{};
  for(unsigned c=0;c<item.components;c++){components[c].dx=components[c].dy=1;components[c].w=w;components[c].h=h;components[c].prec=item.precision;components[c].sgnd=item.signedSamples;}
  auto image=opj_image_create(item.components,components,item.components<=2?OPJ_CLRSPC_GRAY:OPJ_CLRSPC_SRGB);if(!image)return 3;
  image->x1=w;image->y1=h;if(item.components==2||item.components==4)image->comps[item.components-1].alpha=1;
  std::vector<unsigned char> expected(w*h*4);
  for(unsigned y=0;y<h;y++)for(unsigned x=0;x<w;x++){
   const auto i=y*w+x;unsigned char values[]={static_cast<unsigned char>(x*4),static_cast<unsigned char>(y*8),static_cast<unsigned char>((x+y)*2),static_cast<unsigned char>((x*7+y*11)%256)};
   for(unsigned c=0;c<item.components;c++){
    unsigned value=values[(item.components==2&&c==1)?3:c];
    image->comps[c].data[i]=static_cast<int>(item.precision==16?value*257:value)-(item.signedSamples?32768:0);
   }
   expected[i*4]=item.components<=2?values[0]:values[2];expected[i*4+1]=item.components<=2?values[0]:values[1];expected[i*4+2]=values[0];expected[i*4+3]=(item.components==2||item.components==4)?values[3]:255;
  }
  const auto path=dir+"/"+item.name+".jp2";auto stream=opj_stream_create_default_file_stream(path.c_str(),OPJ_FALSE);auto codec=opj_create_compress(item.raw?OPJ_CODEC_J2K:OPJ_CODEC_JP2);
  opj_cparameters_t parameters{};opj_set_default_encoder_parameters(&parameters);parameters.tcp_numlayers=1;parameters.tcp_rates[0]=0;parameters.cp_disto_alloc=1;parameters.numresolution=4;
  bool ok=stream&&codec&&opj_setup_encoder(codec,&parameters,image)&&opj_start_compress(codec,image,stream)&&opj_encode(codec,stream)&&opj_end_compress(codec,stream);
  if(stream)opj_stream_destroy(stream);if(codec)opj_destroy_codec(codec);opj_image_destroy(image);if(!ok)return 4;
  std::ofstream bytes(dir+"/"+item.name+".expected",std::ios::binary);bytes.write(reinterpret_cast<const char*>(expected.data()),expected.size());
 }
 return 0;
}
