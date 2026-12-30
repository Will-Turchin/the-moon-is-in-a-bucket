using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Pond;

partial class Desktop {
    [StructLayout(LayoutKind.Sequential)]struct Mesh {
        public int n,tri;
        public IntPtr p,uv,uv2,norm,tangent,color,indices,anim,an,bones,weights,matrices;
        public int count,vao;
        public IntPtr vbo;
    }
    [StructLayout(LayoutKind.Sequential)]struct Shader {public uint id;public IntPtr locs;}
    [StructLayout(LayoutKind.Sequential)]struct Material {public Shader shader;public IntPtr maps;public float a,b,c,d;}
    [StructLayout(LayoutKind.Sequential)]struct Matrix {public float a,b,c,d,e,f,g,h,i,j,k,l,m,n,o,p;}
    [StructLayout(LayoutKind.Sequential)]struct Tex {public uint id;public int w,h,mips,fmt;}
    [StructLayout(LayoutKind.Sequential)]struct Image {public IntPtr bytes;public int w,h,mips,fmt;}
    [StructLayout(LayoutKind.Sequential)]struct Quad {public float x,y,w,h;public Quad(float x,float y,float w,float h){this.x=x;this.y=y;this.w=w;this.h=h;}}
    [StructLayout(LayoutKind.Sequential)]struct Stream {public IntPtr buffer,processor;public int rate,size,channels;}
    [StructLayout(LayoutKind.Sequential)]struct Sound {public Stream stream;public int frames;}
    [StructLayout(LayoutKind.Sequential)]struct Music {public Stream stream;public int frames,loop,type;public IntPtr data;}
    [StructLayout(LayoutKind.Sequential)]struct Target {public uint id;public Tex texture,depth;}
    const CallingConvention CC=CallingConvention.Cdecl;
    [DllImport(Lib,CallingConvention=CC)] static extern void UploadMesh(ref Mesh mesh,byte dynamic);
    [DllImport(Lib,CallingConvention=CC)] static extern Target LoadRenderTexture(int w,int h);
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadRenderTexture(Target target);
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadTexture(Tex texture);
    [DllImport(Lib,CallingConvention=CC)] static extern void BeginTextureMode(Target target);
    [DllImport(Lib,CallingConvention=CC)] static extern void EndTextureMode();
    [DllImport(Lib,CallingConvention=CC)] static extern void UpdateTexture(Tex texture,float[] pixels);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetTextureWrap(Tex texture,int wrap);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetMaterialTexture(ref Material material,int map,Tex texture);
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadMesh(Mesh mesh);
    [DllImport(Lib,CallingConvention=CC)] static extern void DrawMesh(Mesh mesh,Material mat,Matrix matrix);
    [DllImport(Lib,CallingConvention=CC)] static extern Material LoadMaterialDefault();
    [DllImport(Lib,CallingConvention=CC)] static extern Shader LoadShaderFromMemory(string vs,string fs);
    [DllImport(Lib,CallingConvention=CC)] static extern int GetShaderLocation(Shader shader,string name);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetShaderValueV(Shader shader,int loc,float[] data,int type,int count);
    [DllImport(Lib,CallingConvention=CC)] static extern uint rlLoadFramebuffer();
    [DllImport(Lib,CallingConvention=CC)] static extern uint rlLoadTexture(IntPtr data,int w,int h,int format,int mips);
    [DllImport(Lib,CallingConvention=CC)] static extern uint rlLoadTextureDepth(int w,int h,byte buffer);
    [DllImport(Lib,CallingConvention=CC)] static extern void rlFramebufferAttach(uint fbo,uint texture,int attach,int kind,int mip);
    [DllImport(Lib,CallingConvention=CC)] static extern byte rlFramebufferComplete(uint fbo);
    [DllImport(Lib,CallingConvention=CC)] static extern void rlEnableScissorTest();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlDisableScissorTest();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlScissor(int x,int y,int w,int h);
    [DllImport(Lib,CallingConvention=CC)] static extern void rlClearColor(byte r,byte g,byte b,byte a);
    [DllImport(Lib,CallingConvention=CC)] static extern void rlDisableDepthMask();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlEnableDepthMask();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlDisableBackfaceCulling();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlEnableBackfaceCulling();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlSetClipPlanes(double near,double far);
    [DllImport(Lib,CallingConvention=CC)] static extern void rlDisableDepthTest();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlEnableDepthTest();
    [DllImport(Lib,CallingConvention=CC)] static extern Tex LoadTextureFromImage(Image img);
    [DllImport(Lib,CallingConvention=CC)] static extern void DrawTexturePro(Tex texture,Quad src,Quad dst,Mouse origin,float rot,uint tint);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetTextureFilter(Tex texture,int filter);
    [DllImport(Lib,CallingConvention=CC)] static extern void TakeScreenshot(string path);
    [DllImport(Lib,CallingConvention=CC)] static extern void InitAudioDevice();
    [DllImport(Lib,CallingConvention=CC)] static extern byte IsAudioDeviceReady();
    [DllImport(Lib,CallingConvention=CC)] static extern Music LoadMusicStream(string path);
    [DllImport(Lib,CallingConvention=CC)] static extern void UpdateMusicStream(Music music);
    [DllImport(Lib,CallingConvention=CC)] static extern void PlayMusicStream(Music music);
    [DllImport(Lib,CallingConvention=CC)] static extern void StopMusicStream(Music music);
    [DllImport(Lib,CallingConvention=CC)] static extern void SeekMusicStream(Music music,float seconds);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetMusicVolume(Music music,float v);
    [DllImport(Lib,CallingConvention=CC)] static extern Sound LoadSound(string path);
    [DllImport(Lib,CallingConvention=CC)] static extern Sound LoadSoundAlias(Sound s);
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadSoundAlias(Sound s);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetSoundPan(Sound s,float pan);
    [DllImport(Lib,CallingConvention=CC)] static extern byte IsSoundPlaying(Sound s);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetSoundVolume(Sound s,float v);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetSoundPitch(Sound s,float v);
    [DllImport(Lib,CallingConvention=CC)] static extern void PlaySound(Sound s);
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadSound(Sound s);
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadMusicStream(Music m);
    [DllImport(Lib,CallingConvention=CC)] static extern void CloseAudioDevice();
    [DllImport(Lib,CallingConvention=CC)] static extern void SetMasterVolume(float v);
    readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    readonly Dictionary<string,Sound[]> clips=new Dictionary<string,Sound[]>();
    readonly Music[] streams=new Music[Score.Tracks.Length];
    bool audio;
    Material mat;
    Tex sheet;
    int eyeLoc,lightsLoc,clarityLoc;
    readonly int[] moonLocs=new int[3],lunaLocs=new int[8];
    Material luna,active;
    Tex relief,ripples;
    Target probe,umbra;
    Material caster;
    readonly int[] castLocs=new int[5];
    int hearthLoc;
    bool shading;
    public Desktop(bool sound=false){
        string data=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data");
        string FileAt(string n)=>Path.Combine(data,n);
        mat=LoadMaterialDefault();
        mat.shader=LoadShaderFromMemory(File.ReadAllText(FileAt("fernVS.txt")),File.ReadAllText(FileAt("fernFS.txt")));
        eyeLoc=GetShaderLocation(mat.shader,"eye");lightsLoc=GetShaderLocation(mat.shader,"lamps[0]");
        if(eyeLoc<0||lightsLoc<0)throw new Exception("Forest shader failed to link");
        clarityLoc=GetShaderLocation(mat.shader,"clarity");
        hearthLoc=GetShaderLocation(mat.shader,"hearth");
        string[] names={"moon","moonTint","moonLean"};
        for(int i=0;i<3;i++)moonLocs[i]=GetShaderLocation(mat.shader,names[i]);
        luna=LoadMaterialDefault();
        luna.shader=LoadShaderFromMemory(File.ReadAllText(FileAt("lunaVS.txt")),File.ReadAllText(FileAt("lunaFS.txt")));
        names=new[]{"eye","axisX","axisY","axisZ","orb","pool","glow","mood"};
        for(int i=0;i<8;i++)if((lunaLocs[i]=GetShaderLocation(luna.shader,names[i]))<0)throw new Exception("Moon shader failed to link: "+names[i]);
        active=mat;
        probe=LoadRenderTexture(1024,1024);SetTextureFilter(probe.texture,1);SetTextureWrap(probe.texture,1);
        ripples=Texture(new float[Moon.N*Moon.N*4],Moon.N,Moon.N,10);SetTextureWrap(ripples,1);
        SetMaterialTexture(ref luna,1,ripples);SetMaterialTexture(ref luna,2,probe.texture);
        // Distances from each flame, read back by the forest shader.
        caster=LoadMaterialDefault();
        caster.shader=LoadShaderFromMemory(File.ReadAllText(FileAt("umbraVS.txt")),File.ReadAllText(FileAt("umbraFS.txt")));
        names=new[]{"beam","beamX","beamY","beamZ","window1"};
        for(int i=0;i<5;i++)if((castLocs[i]=GetShaderLocation(caster.shader,names[i]))<0)throw new Exception("Shadow shader failed to link: "+names[i]);
        umbra=new Target{id=rlLoadFramebuffer(),texture=new Tex{id=rlLoadTexture(IntPtr.Zero,Atlas4k,Atlas4k,8,1),w=Atlas4k,h=Atlas4k,mips=1,fmt=8},
            depth=new Tex{id=rlLoadTextureDepth(Atlas4k,Atlas4k,1),w=Atlas4k,h=Atlas4k,mips=1,fmt=19}};
        rlFramebufferAttach(umbra.id,umbra.texture.id,0,100,0);rlFramebufferAttach(umbra.id,umbra.depth.id,100,200,0);
        if(rlFramebufferComplete(umbra.id)==0)throw new Exception("Shadow atlas is incomplete");
        SetMaterialTexture(ref mat,1,umbra.texture);
        rlSetClipPlanes(.04,420);
        Load(File.ReadAllBytes(FileAt("folio.bytes")),File.ReadAllBytes(FileAt("vellum.bytes")));
        if(!sound)return;
        InitAudioDevice();
        if(IsAudioDeviceReady()==0)return;
        audio=true;
        foreach(Track t in Score.Tracks){
            var m=LoadMusicStream(FileAt(Score.File(t)+".ogg"));
            m.loop=Score.Loop(t)?1:0;
            streams[(int)t]=m;
        }
        foreach(string path in Directory.GetFiles(data,"*.ogg")){
            string id=Path.GetFileNameWithoutExtension(path);
            if(id.StartsWith("score_") || id=="forest" || id=="trailer")continue;
            var s=LoadSound(path);
            if(s.frames>0)clips.Add(id,new[]{s,LoadSoundAlias(s),LoadSoundAlias(s)});
        }
    }
    void Release(){
        UnloadRenderTexture(probe);UnloadRenderTexture(umbra);UnloadTexture(ripples);UnloadTexture(relief);
        if(audio){
            foreach(var pool in clips.Values){
                UnloadSoundAlias(pool[2]);UnloadSoundAlias(pool[1]);UnloadSound(pool[0]);
            }
            foreach(var m in streams)if(m.frames>0)UnloadMusicStream(m);
            CloseAudioDevice();
        }
        foreach(var mesh in meshes.Values)UnloadMesh(mesh);
    }
    protected override void MixTrack(Track track,float volume,float? startAt,bool stop){
#if REEL
        RecordTrack(track,volume,startAt,stop);
#endif
        var m=streams[(int)track];
        if(!audio || m.frames==0)return;
        if(stop){StopMusicStream(m);return;}
        SetMusicVolume(m,volume*settings.Level(track));
        if(startAt.HasValue){
            PlayMusicStream(m);
            if(startAt.Value>0)SeekMusicStream(m,startAt.Value%(m.frames/(float)m.stream.rate));
        }
        UpdateMusicStream(m);
    }
    protected override void Cue(string id,float volume,float pitch=1,float pan=0){
#if REEL
        RecordCue(id,volume,pitch,pan);
#endif
        if(Rolling){Heard(id,volume,pitch,pan);return;}
        if(audio && clips.TryGetValue(id,out var pool)){
            var s=pool[0];
            foreach(var voice in pool)if(IsSoundPlaying(voice)==0){s=voice;break;}
            // raylib's left-channel gain increases with pan.
            SetSoundPan(s,.5f-.5f*pan);
            SetSoundPitch(s,pitch);SetSoundVolume(s,volume*settings.Effects);PlaySound(s);
        }
    }
    protected override void Upload(string id,V[] pos,V[] norm,uint[] color){
        if(meshes.TryGetValue(id,out var old))UnloadMesh(old);
        // Material variants reuse the source arrays. Convert to raylib space
        // on private copies so a second upload cannot reverse the winding.
        pos=Array.ConvertAll(pos,Flip);
        norm=Array.ConvertAll(norm,Flip);
        var p=GCHandle.Alloc(pos,GCHandleType.Pinned);
        var n=GCHandle.Alloc(norm,GCHandleType.Pinned);
        var c=GCHandle.Alloc(color,GCHandleType.Pinned);
        var uv=GCHandle.Alloc(new float[pos.Length*2],GCHandleType.Pinned);
        try{
            var mesh=new Mesh{n=pos.Length,tri=pos.Length/3,p=p.AddrOfPinnedObject(),norm=n.AddrOfPinnedObject(),
                color=c.AddrOfPinnedObject(),uv=uv.AddrOfPinnedObject()};
            UploadMesh(ref mesh,0);
            mesh.p=mesh.norm=mesh.color=mesh.uv=IntPtr.Zero;
            meshes[id]=mesh;
        }finally{p.Free();n.Free();c.Free();uv.Free();}
    }
    static Tex Texture(Array pixels,int w,int h,int format){
        var pin=GCHandle.Alloc(pixels,GCHandleType.Pinned);
        var t=LoadTextureFromImage(new Image{bytes=pin.AddrOfPinnedObject(),w=w,h=h,mips=1,fmt=format});
        pin.Free();SetTextureFilter(t,1);return t;
    }
    protected override void Relief(byte[] rgba,int w,int h){
        relief=Texture(rgba,w,h,7);SetMaterialTexture(ref luna,0,relief);
    }
    protected override void Pool(float[] texels,int n,float[] u){
        UpdateTexture(ripples,texels);
        for(int i=0;i<4;i++)SetShaderValueV(luna.shader,lunaLocs[i],new[]{u[i*4],u[i*4+1],u[i*4+2]},2,1);
        for(int i=4;i<8;i++)SetShaderValueV(luna.shader,lunaLocs[i],new[]{u[i*4],u[i*4+1],u[i*4+2],u[i*4+3]},3,1);
    }
    protected override void Light(V p,float[] lamps,float[] moon){
        for(int i=0;i<3;i++)SetShaderValueV(mat.shader,moonLocs[i],new[]{moon[i*4],moon[i*4+1],moon[i*4+2],moon[i*4+3]},3,1);
        SetShaderValueV(mat.shader,hearthLoc,new[]{moon[16],moon[17],moon[18],moon[19]},3,1);
        SetShaderValueV(mat.shader,clarityLoc,new[]{moon[12]},0,1);
        SetShaderValueV(mat.shader,eyeLoc,new[]{p.x,p.y,p.z},2,1);
        SetShaderValueV(mat.shader,lightsLoc,lamps,3,Lamps*2);
    }
    protected override void OpenShade(){
        BeginTextureMode(umbra);rlEnableDepthTest();rlEnableDepthMask();rlDisableBackfaceCulling();rlEnableScissorTest();rlClearColor(255,255,255,255);shading=true;
    }
    protected override void ShadeSquare(int x,int y,int size,V light,V right,V up,V ahead,float near){
        rlScissor(x,y,size,size);glClear(0x4100);
        V[] v={light,right,up,ahead};
        for(int i=0;i<4;i++)SetShaderValueV(caster.shader,castLocs[i],new[]{v[i].x,v[i].y,v[i].z},2,1);
        SetShaderValueV(caster.shader,castLocs[4],new[]{x,y,size,near},3,1);
    }
    protected override void CloseShade(){
        shading=false;rlDisableScissorTest();rlEnableBackfaceCulling();rlDisableDepthTest();EndTextureMode();
    }
    protected override void Stamp(string id,Pose t){
        if(Noted(id,t))return;
        var m=new Matrix{
            a=t.x.x,b=t.y.x,c=-t.z.x,d=t.p.x,
            e=t.x.y,f=t.y.y,g=-t.z.y,h=t.p.y,
            i=-t.x.z,j=-t.y.z,k=t.z.z,l=-t.p.z,p=1};
        DrawMesh(meshes[id],shading?caster:active,m);
    }
    [DllImport("opengl32.dll")] static extern void glClear(uint flags);
    protected override void Layer(int pass){
        active=pass==5?luna:mat;
        if(pass==1||pass==3){rlDisableDepthMask();rlDisableBackfaceCulling();}
        else {rlEnableDepthMask();rlEnableBackfaceCulling();}
        if(pass==2)glClear(0x100);
    }
    protected override void Atlas(byte[] bytes){
        var pin=GCHandle.Alloc(bytes,GCHandleType.Pinned);
        sheet=LoadTextureFromImage(new Image{bytes=pin.AddrOfPinnedObject(),w=2048,h=1024,mips=1,fmt=7});
        pin.Free();SetTextureFilter(sheet,1);
    }
    protected override void Blit(float u,float v,float w,float h,float x,float y,float width,float height,int tint){
        DrawTexturePro(sheet,new Quad(u,v,w,h),new Quad(ox+x*scale,oy+y*scale,width*scale,height*scale),new Mouse(),0,Rolling?Color(tint)&0xffffff|(uint)(255*inkAlpha+.5f)<<24:Color(tint));
    }
}
