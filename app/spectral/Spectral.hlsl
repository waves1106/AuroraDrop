// SPDX-License-Identifier: GPL-2.0-only
// Reference Port: glow.frag, Copyright (c) 2026 Kai Cryan, MIT.
// Activation study: Glow.metal, Copyright (c) 2026 adsurfb0ard, MIT.
// Full notices: docs/aurora/phase03/licenses. No Apple implementation or assets.
cbuffer Parameters : register(b0) {
    float4 viewport; float4 wave; float4 optical; float4 tint;
    float4 orb; float4 life; float4 extra0; float4 extra1;
    float4 glowShape; // width, rim gain, energy band gain, inward depth
    float4 glowMotion; // flow speed, breathing, color perturbation, arrival energy
    float4 glowLife; // arrival seconds, settlement rate, departure seconds, corner px
    float4 glowMode; // 0 legacy, 1 reference port, 2 refined; transferring
    float4 glowClock; // surface age, integrated flow, reveal, presence (native monotonic clock)
    float4 reserved0; float4 reserved1; float4 reserved2;
    float4 symphonyWaves[5]; // audio-relative start, duration, energy, reserved
    float4 symphony; // kind, native QPC time, range, width
    float4 symphonyClock; // QPC epoch high/low, end, reserved
    float4 symphonyReserved;
};
float4 VS(uint id : SV_VertexID) : SV_POSITION {
    float2 uv=float2((id<<1)&2,id&2);
    return float4(uv*float2(2,-2)+float2(-1,1),0,1);
}
#include "Phase02Legacy.hlsli"
static const float TAU=6.28318530718;
float3 toLinear(float3 c) {return lerp(c/12.92,pow(abs((c+.055)/1.055),2.4),step(.04045,c));}
float3 toSrgb(float3 c) {c=max(c,0);return lerp(c*12.92,1.055*pow(c,1.0/2.4)-.055,step(.0031308,c));}
float3 paletteStop(int i,bool faithful) {
    if(faithful) {
        if(i==0 || i==6)return float3(.184314,.627451,.964706);
        if(i==1 || i==5)return float3(.807843,.466667,.870588);
        if(i==2 || i==4)return float3(.972549,.329412,.447059);
        return float3(.964706,.615686,.168627);
    }
    if(i==0 || i==6)return float3(.345,.749,1);
    if(i==1)return float3(.655,.475,1);
    if(i==2)return float3(1,.400,.545);
    if(i==3)return float3(1,.608,.278);
    if(i==4)return float3(1,.471,.784);
    return float3(.467,.490,1);
}
float3 palette(float x,bool faithful) {
    float q=frac(x)*6;int i=clamp((int)q,0,5);float f=frac(q);f=f*f*(3-2*f);
    float3 a=paletteStop(i,faithful),b=paletteStop(i+1,faithful);
    if(faithful)return lerp(a,b,f);
    return toSrgb(lerp(toLinear(a),toLinear(b),f));
}
float roundedDistance(float2 p,float2 size,float radius) {
    float2 h=size*.5,q=abs(p-h)-(h-radius);
    return length(max(q,0))+min(max(q.x,q.y),0)-radius;
}
// Closest boundary arc length in physical pixels, including circular corners.
// Unlike atan(normalizedPosition), long and short edges share the same travel speed.
float perimeterPhase(float2 p,float2 size,float r) {
    r=max(.01,min(r,min(size.x,size.y)*.25));
    float w=size.x,h=size.y,L=2*(w+h-4*r)+TAU*r,arc=TAU*r*.25;
    float2 v=p-size*.5;float scale=max(abs(v.x)/(w*.5),abs(v.y)/(h*.5));
    float2 b=v/max(scale,.0001)+size*.5;
    if(b.x<r && b.y<r)return (L-arc+(atan2(b.y-r,b.x-r)+3.14159265)*r)/L;
    if(b.x>w-r && b.y<r)return (w-2*r+(atan2(b.y-r,b.x-w+r)+1.57079633)*r)/L;
    if(b.x>w-r && b.y>h-r)return (w-2*r+arc+h-2*r+atan2(b.y-h+r,b.x-w+r)*r)/L;
    if(b.x<r && b.y>h-r)return (2*(w-2*r)+2*arc+h-2*r+(atan2(b.y-h+r,b.x-r)-1.57079633)*r)/L;
    if(b.y<r+.01)return (b.x-r)/L;
    if(b.x>w-r-.01)return (w-2*r+arc+b.y-r)/L;
    if(b.y>h-r-.01)return (w-2*r+arc+h-2*r+arc+w-r-b.x)/L;
    return (2*(w-2*r)+3*arc+h-2*r+h-r-b.y)/L;
}
float3 calibrated(float3 c,float light) {
    float3 rgb=toLinear(c);float l=dot(rgb,float3(.2126,.7152,.0722));
    return saturate(toSrgb(max(0,lerp(l.xxx,rgb,tint.x))*light));
}
float4 edgeField(float2 p,bool faithful,float arrivalAge) {
    float2 size=viewport.xy,h=size*.5;float t=viewport.z,r=glowLife.w;
    float d=max(-roundedDistance(p,size,r),0);
    float a=faithful?atan2((p.y-h.y)/h.y,(p.x-h.x)/h.x)/TAU+.5:frac(perimeterPhase(p,size,r));
    float level=reserved0.x,thinking=reserved0.y;
    float clock=reserved0.z;
    float wob=.035*sin(a*TAU*2+clock*.71)+.025*sin(a*TAU*3-clock*1.13)+.015*sin(a*TAU*5+clock*1.9);
    wob*=glowMotion.z;
    float breathe=.72+glowMotion.y*(.20*sin(a*TAU*3+clock*1.30)+.14*sin(a*TAU*5-clock*.83+1.7)+.10*sin(a*TAU*8+clock*2.30+.4));
    float shimmer=lerp(1,.82+.18*sin(clock*5+a*TAU*2),thinking);
    float w=max(1,glowShape.x*breathe*(.60+1.55*level)*shimmer);
    float reveal=1,burst=0;
    if(faithful) {
        float fromBottom=abs(frac(a-.75+.5)-.5)*2;
        reveal=smoothstep(fromBottom,fromBottom+.25,glowClock.z);
    } else {
        float age=arrivalAge/max(.15,glowLife.x);
        float source=tint.w<.5?.875:tint.w<1.5?.375:tint.w<2.5?.125:.625;
        float travel=abs(frac(a-source+.5)-.5)*2;
        reveal=1-smoothstep(age*2.5-.24,age*2.5+.08,travel);
        burst=sin(saturate(age/1.05)*3.14159265)*exp(-age*max(.1,glowLife.y)*.75)*glowMotion.w;
        w*=1+burst*.8;
    }
    float reach=faithful?glowShape.x*4.5:min(w*4.5*glowShape.w,min(size.x,size.y)*.21);
    if(d>max(reach,2))return 0;
    float k=max(w*.55,3);
    float ds=-k*log(max(1e-30,exp(-p.x/k)+exp(-(size.x-p.x)/k)+exp(-p.y/k)+exp(-(size.y-p.y)/k)));
    ds=max(ds+k*.05,0);
    float rim=exp(-d/1.6);
    float band=exp(-ds/(w*(faithful?.32:.52)));
    float haze=exp(-pow(ds/max(1,w*1.25*glowShape.w),1.4));
    float energy=.90+.70*level;
    float glow=(.85*rim*glowShape.y+.55*band*glowShape.z+.45*haze)*energy*tint.z;
    if(!faithful)glow*=.87+.13*sin(a*TAU*4-clock*.61+wob*8)+burst*.20+life.y*.25;
    float normalPhase=faithful?0:.034*sin(ds/max(1,w)*1.8-clock*.3+a*TAU*3)*glowMotion.z;
    float3 col=palette(a+glowClock.y+wob+normalPhase,faithful);
    col=lerp(col,1,saturate(rim*.16+band*.06*level));
    if(!faithful)col=calibrated(col,1);
    float alpha=saturate(glow)*reveal*glowClock.w*tint.y;
    if(!faithful)alpha*=1-smoothstep(max(0,reach-12),reach,d);
    return float4(col*alpha,alpha);
}
float4 activationField(float2 p,float age,bool outgoing) {
    float progress=saturate(age/max(.2,glowLife.x));
    float envelope=sin(progress*3.14159265)*pow(1-progress,.7)*glowMotion.w;
    if(envelope<.001 || life.w>.5)return 0;
    float2 uv=p/viewport.xy;
    float coordinate=tint.w<.5?uv.x:tint.w<1.5?1-uv.x:tint.w<2.5?uv.y:1-uv.y;
    float crossAxis=tint.w<1.5?uv.y:uv.x;
    float front=progress*1.42-.13;
    coordinate+=.055*sin(crossAxis*5+progress*2)+.026*sin(crossAxis*11-progress*1.8);
    float distance=(coordinate-front)/(.18+.08*sin(crossAxis*4+progress));
    float body=exp(-distance*distance*2.4);
    float phase=.31*crossAxis+.21*coordinate+.13*sin(uv.y*4-uv.x*3+progress)+glowClock.y;
    float3 col=calibrated(palette(phase,false),1.1);
    float alpha=saturate(body*envelope*.95)*glowClock.w*tint.y;
    return float4(col*alpha,alpha);
}
float4 orbField(float2 p) {
    float2 q=(p-viewport.xy*.5)/max(30,orb.x);float rr=length(q),a=atan2(q.y,q.x),f=viewport.z*orb.y;
    float edge=1+orb.z*(.55*sin(a*3+f*.7)+.30*sin(a*5-f*.43)+.15*sin(a*2+f*.3));
    float sd=(rr-edge)*orb.x;
    if(sd>30)return 0;
    float field=.15*q.x+.22*q.y+.19*sin(q.x*2.5-q.y*1.3+f*.4)+.09*sin(q.y*4.1+q.x*1.1-f*.3)+glowClock.y*.6;
    float3 color=palette(field+.45,false);
    float z=sqrt(saturate(1-rr*rr));
    float light=.60+.40*z+.10*sin(q.y*5+q.x*2+f*.6);
    color=calibrated(color,light*(.7+tint.z*.5));
    float pearl=pow(saturate(z*.8-q.y*.25-q.x*.15),12)*.14;
    color=lerp(color,float3(.94,.97,1),pearl);
    float center=orb.w*(1-smoothstep(.61,.93,rr));
    color=lerp(color,float3(.95,.965,.99),center*.98);
    float alpha=(1-smoothstep(-1.5,2,sd))*.99;
    alpha=max(alpha,exp(-max(0,sd)/7)*.12*smoothstep(-1,1,sd));
    alpha*=tint.y*glowClock.w;
    return float4(color*alpha,alpha);
}
// Original approved field remains unchanged when symphony.x == 0.
float4 symphonyField(float2 p) {
    if(symphony.x<.5 || symphony.y<0 || symphony.y>symphonyClock.z || life.w>.5)return 0;
    float2 v=p-viewport.xy*.5;float a=atan2(v.y,v.x),d=length(v),diagonal=length(viewport.xy*.5);
    float4 result=0;
    [unroll]for(int i=0;i<5;i++) {
        float4 waveData=symphonyWaves[i];float u=(symphony.y-waveData.x)/max(.15,waveData.y);
        if(waveData.z<=0 || u<=0 || u>=1)continue;
        float travel=1-pow(saturate(1-u),3); // rapid release, soft deceleration
        float phase=a/TAU+glowClock.y+(.042*sin(a*3-u*2)+.025*sin(a*7+u))*glowMotion.z;
        float radius=lerp(orb.x*.8,diagonal*1.12*symphony.z,travel);
        float shape=1+.025*sin(a*3-viewport.z*.3)+.012*sin(a*5+u*2);
        float width=max(24,lerp(orb.x*.72,diagonal*.16,u)*symphony.w*(.75+.25*glowShape.x/64));
        float normal=(d-radius*shape)/width;
        float core=exp(-normal*normal*5),body=exp(-normal*normal*1.7),haze=exp(-abs(normal)*2.2);
        float envelope=smoothstep(0,.18,u)*pow(saturate(1-u),1.15*max(.1,symphonyClock.w))*waveData.z;
        float3 color=calibrated(palette(phase+.055*sin(normal*2+a*3),false),1);
        color=lerp(color,float3(.94,.965,1),core*.08);
        float alpha=saturate((core*.16*glowShape.y/.58+body*.66*glowShape.z/1.22+haze*.23*glowShape.w/.83)*envelope*tint.z)*glowClock.w*tint.y;
        float4 layer=float4(color*alpha,alpha);result=layer+result*(1-layer.a);
    }
    if(symphony.x>1.5){
        float lastEnd=0;[unroll]for(int j=0;j<5;j++)if(symphonyWaves[j].z>0)lastEnd=max(lastEnd,symphonyWaves[j].x+symphonyWaves[j].y);
        if(symphony.y>lastEnd){float tail=pow(saturate((symphonyClock.z-symphony.y)/max(.01,symphonyClock.z-lastEnd)),max(.1,symphonyClock.w));float4 glow=edgeField(p,false,glowLife.x*2);glow*=tail*.12;result=glow+result*(1-glow.a);}
    }
    return result;
}
float4 approvedPS(float4 position) {
    bool faithful=glowMode.x<1.5;
    float4 result=0;
    if(viewport.w<.5) {
        result=edgeField(position.xy,faithful,glowClock.x);
        if(!faithful){float4 arrival=activationField(position.xy,glowClock.x,false);result=result+arrival*(1-result.a);}
    } else {
        result=orbField(position.xy);
        if(viewport.w>1.5) {
            float progress=saturate(extra0.x/max(.4,glowLife.x*1.7));
            float diagonal=length(viewport.xy*.5),radius=lerp(orb.x,diagonal*1.2,1-pow(1-progress,1.6));
            float2 v=position.xy-viewport.xy*.5;float a=atan2(v.y,v.x);
            float thick=lerp(orb.x*.8,diagonal*.22,progress);
            float dist=(length(v)-radius*(1+.025*sin(a*3-viewport.z*.3)))/max(1,thick);
            float alpha=exp(-dist*dist*2)*sin(progress*3.14159265)*.9*glowClock.w;
            float3 c=calibrated(palette(a/TAU+glowClock.y+.06*sin(dist*2+a*3),false),1);
            float4 release=float4(c*alpha,alpha);result=release+result*(1-release.a);
            float4 edge=edgeField(position.xy,faithful,extra0.x);
            edge*=smoothstep(.35,1,progress);result=edge+result*(1-edge.a);
        }
    }
    return result;
}
float4 PS(float4 position : SV_POSITION) : SV_TARGET {
    if(glowMode.x<.5)return LegacyPS(position);
    float4 base=approvedPS(position);
    if(symphony.x<.5)return base;
    float4 burst=symphonyField(position.xy);return burst+base*(1-burst.a);
}
