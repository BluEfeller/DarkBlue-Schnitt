// BGRA8 preview compositor. Buffers belong to the C# caller.
#ifdef _WIN32
#define API extern "C" __declspec(dllexport)
#else
#define API extern "C"
#endif
static inline int clamp8(int x){return x<0?0:x>255?255:x;}
API void Peaks(const short* pcm,int count,float* peaks,int bins){
    if(count<=0 || bins<=0)return;
    for(int i=0;i<count;i++){
        int n=(int)((long long)i*bins/count);
        float level=(pcm[i]<0?-pcm[i]:pcm[i])/32768.f;
        if(level>peaks[n])peaks[n]=level;
    }
}
API void Blend(unsigned char* dst,const unsigned char* src,int w,int h,
 int left,int top,int width,int height,int opacity,int bright,int contrast,int sat,
 int key,int threshold,int softness){
    if(width<=0 || height<=0 || !opacity)return;
    int x0=left>0?left:0, y0=top>0?top:0;
    int x1=left+width<w?left+width:w, y1=top+height<h?top+height:h;
    int step=(w<<16)/width;
    for(int y=y0;y<y1;y++){
        int sy=(y-top)*h/height;
        int u=(x0-left)*step;
        for(int x=x0;x<x1;x++,u+=step){
            const auto* s=src+4*(sy*w+(u>>16));
            if(!s[3])continue;
            auto* d=dst+4*(y*w+x);
            if(s[3]==255 && opacity==255 && key<0 && !bright && contrast==256 && sat==256){
                d[0]=s[0];d[1]=s[1];d[2]=s[2];d[3]=255;continue;
            }
            int b=s[0],g=s[1],r=s[2],a=s[3]*opacity/255;
            if(key>=0){
                int db=b-(key&255),dg=g-((key>>8)&255),dr=r-((key>>16)&255);
                int dist=db*db+dg*dg+dr*dr;
                if(dist<=threshold)continue;
                if(dist<threshold+softness)a=a*(dist-threshold)/softness;
            }
            if(bright||contrast!=256||sat!=256){
                int l=(77*r+150*g+29*b)>>8;
                int value=((l-128)*contrast>>8)+128+bright;
                b=clamp8(value+((b-l)*sat>>8));g=clamp8(value+((g-l)*sat>>8));r=clamp8(value+((r-l)*sat>>8));
            }
            d[0]=(unsigned char)((b*a+d[0]*(255-a)+127)/255);
            d[1]=(unsigned char)((g*a+d[1]*(255-a)+127)/255);
            d[2]=(unsigned char)((r*a+d[2]*(255-a)+127)/255);
            d[3]=255;
        }
    }
}
