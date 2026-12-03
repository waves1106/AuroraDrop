// SPDX-License-Identifier: GPL-2.0-only
// Phase 02, retained only as a visual comparison.
float3 legacy_linearize(float3 c) { return lerp(c/12.92,pow(abs((c+.055)/1.055),2.4),step(.04045,c)); }
float3 legacy_encode(float3 c) { c=max(c,0);return lerp(c*12.92,1.055*pow(c,1/2.4)-.055,step(.0031308,c)); }
float3 legacy_spectrum(float u) {
    // A continuous, deliberately slow moving palette, interpolated in linear light.
    float3 palette[7]={float3(1,.604,.314),float3(1,.349,.490),float3(.957,.361,.718),float3(.655,.420,1),float3(.467,.486,1),float3(.333,.749,1),float3(1,.604,.314)};
    float q=frac(u)*6;int i=min(5,(int)q);float f=frac(q);f=f*f*(3-2*f);
    float3 c=lerp(legacy_linearize(palette[i]),legacy_linearize(palette[i+1]),f);
    float lum=dot(c,float3(.2126,.7152,.0722));return max(0,lerp(lum.xxx,c,tint.x));
}
void legacy_over(inout float4 result,float3 color,float alpha) {
    alpha=saturate(alpha);result.rgb=color*alpha+result.rgb*(1-alpha);result.a=alpha+result.a*(1-alpha);
}
float legacy_gaussian(float d,float width) { float x=d/max(.35,width);return exp2(-1.442695*x*x); }
void legacy_front(inout float4 result,float distance,float tangent,float phase,float t,float envelope) {
    float body=legacy_gaussian(distance,optical.y);
    float core=legacy_gaussian(distance,optical.x);
    float bloom=legacy_gaussian(distance,optical.z)*optical.w;
    float energy=body*.88+core*.76+bloom*.16;
    float alpha=saturate(energy)*tint.y*envelope;
    float3 pigment=legacy_spectrum(tangent*.38+t*.025+phase*.061+.055*sin(tangent*5-t*.22+phase));
    float3 c=lerp(pigment,legacy_linearize(float3(1,.949,.988)),core*.28);
    c*=.82+tint.z*.5+life.y*.16;
    legacy_over(result,c,alpha);
}
float4 LegacyPS(float4 position : SV_POSITION) : SV_TARGET {
    float2 size=viewport.xy;float2 px=position.xy;float t=viewport.z;
    float4 result=0;
    if(viewport.w<.5) {
        bool vertical=tint.w>1.5;bool reverse=tint.w==1 || tint.w==3;
        float mainSize=vertical?size.y:size.x,crossSize=vertical?size.x:size.y;
        float main=vertical?px.y:px.x;if(reverse)main=mainSize-main;
        float y=(vertical?px.x:px.y)/crossSize*2-1;
        float curve=wave.z*crossSize;
        float margin=abs(curve)+optical.z*5+100;
        float spacing=max(.12,wave.y)*mainSize;
        float cycle=max(mainSize+margin*2,wave.x*spacing);
        [loop] for(int i=0;i<(int)wave.x;i++) {
            float phase=i*2.39996;
            float travel=fmod(t*wave.w+i*spacing+sin(phase)*spacing*.075,cycle)-margin;
            float shape=curve*(1-y*y)+crossSize*.012*sin(y*3.3+t*.43+phase)+crossSize*.006*sin(y*7-t*.18+phase);
            float slope=(-4*curve*y/crossSize)+.0792*cos(y*3.3+t*.43+phase)+.084*cos(y*7-t*.18+phase);
            float distance=abs(main-travel-shape)/sqrt(1+slope*slope);
            if(distance>max(optical.z*3,optical.y*5))continue;
            float envelope=smoothstep(-margin,-margin*.45,travel)*(1-smoothstep(mainSize+margin*.45,mainSize+margin,travel));
            legacy_front(result,distance,y*.5+.5,phase,t,envelope);
        }
    } else {
        float2 p=(px-size*.5)/max(30,orb.x);float radius=length(p);float angle=atan2(p.y,p.x);
        float flow=t*orb.y;
        float edge=1+orb.z*(.52*sin(angle*3+flow*.7)+.30*sin(angle*5-flow*.43)+.18*sin(angle*2+flow*.3));
        float sd=(radius-edge)*orb.x;
        if(sd<optical.z*3) {
            float z=sqrt(saturate(1-radius*radius));
            // Advected bands across a shaded spherical volume, not additive blurred circles.
            float field=.18*p.x+.24*p.y+.23*sin(p.x*2.7-p.y*1.8+flow*.45)+.11*sin(p.y*4+p.x*1.3-flow*.32)+flow*.035;
            float3 pigment=legacy_spectrum(field+.55);
            float fold=.5+.5*sin(p.x*5+p.y*3+sin(p.y*4-flow*.4)*1.2+flow*.62);
            pigment=lerp(pigment,legacy_spectrum(field+.18),fold*.28);
            float diffuse=.48+.43*z+.14*dot(normalize(float3(p,z)),normalize(float3(-.4,-.65,1)));
            float spec=pow(saturate(dot(normalize(float3(p,z)),normalize(float3(-.35,-.55,1)))),35)*.22;
            float3 color=pigment*diffuse+spec*legacy_linearize(float3(1,.949,.988));
            float hollow=orb.w*(1-smoothstep(.55,.91,radius));
            color=lerp(color,legacy_linearize(float3(.94,.955,.99)),hollow*.94);
            float alpha=(1-smoothstep(-1.3,1.3,sd))*.98*tint.y;
            legacy_over(result,color*(.8+tint.z*.4),alpha);
            float rim=legacy_gaussian(sd,optical.y*.5);
            legacy_over(result,legacy_spectrum(angle/6.283185+.55+flow*.027),rim*.30*tint.y);
            float bloom=legacy_gaussian(max(0,sd),optical.z)*smoothstep(-2,4,sd)*optical.w*.16;
            legacy_over(result,legacy_spectrum(angle/6.283185+.55+flow*.027),bloom*tint.y);
        }
        if(viewport.w>1.5) {
            // Outgoing fronts begin only when the adapter enters real transferring state.
            [loop]for(int j=0;j<(int)wave.x;j++) {
                float cycle=max(size.x,size.y)*.85;
                float launched=extra0.x*wave.w-j*wave.y*size.x*.6;
                if(launched<0)continue;
                float rr=fmod(launched,cycle)+orb.x;
                float2 d=px-size*.5;float a=atan2(d.y,d.x);
                float irregular=rr*(1+wave.z*.14*sin(a*3+t*.3)+.018*sin(a*5-t*.18));
                float dist=abs(length(d)-irregular);
                // Limited curved arcs with softly feathered ends, not concentric full circles.
                float arc=pow(saturate(.5+.5*cos(a-j*.65-.2*sin(t*.2))),.55);
                legacy_front(result,dist,a/6.283185+.5,j*1.7,t,arc*saturate(1-rr/(cycle+orb.x)));
            }
        }
    }
    if(result.a<.0002)return 0;
    float3 straight=legacy_encode(saturate(result.rgb/max(result.a,.0001)));
    float alpha=saturate(result.a*life.x);
    // Output is explicitly premultiplied sRGB for DXGI_ALPHA_MODE_PREMULTIPLIED.
    return float4(straight*alpha,alpha);
}
