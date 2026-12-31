// Plays and prints the trailer. The film itself is in MoonBucket/Assets/Game/Trailer*.cs.
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Pond;

partial class Desktop {
    [DllImport(Lib,CallingConvention=CC)] static extern Image LoadImageFromTexture(Tex texture);
    [DllImport(Lib,CallingConvention=CC)] static extern void ImageFlipVertical(ref Image image);
    [DllImport(Lib,CallingConvention=CC)] static extern byte ExportImage(Image image,string path);
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadImage(Image image);
    [DllImport(Lib,CallingConvention=CC)] static extern void BeginShaderMode(Shader shader);
    [DllImport(Lib,CallingConvention=CC)] static extern void EndShaderMode();
    [DllImport(Lib,CallingConvention=CC)] static extern void UnloadShader(Shader shader);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetShaderValueTexture(Shader shader,int loc,Tex texture);
    [DllImport(Lib,CallingConvention=CC)] static extern Matrix rlGetMatrixProjection();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlSetMatrixProjection(Matrix matrix);
    [DllImport(Lib,CallingConvention=CC)] static extern void BeginBlendMode(int mode);
    [DllImport(Lib,CallingConvention=CC)] static extern void EndBlendMode();
    [DllImport(Lib,CallingConvention=CC)] static extern void rlSetBlendFactorsSeparate(int src,int dst,int srcA,int dstA,int eq,int eqA);
    [DllImport(Lib,CallingConvention=CC)] static extern void rlEnableFramebuffer(uint id);
    [DllImport(Lib,CallingConvention=CC)] static extern void rlDisableFramebuffer();
    [DllImport(Lib,CallingConvention=CC)] static extern void PauseMusicStream(Music m);
    [DllImport(Lib,CallingConvention=CC)] static extern void ResumeMusicStream(Music m);
    [DllImport(Lib,CallingConvention=CC)] static extern float GetMusicTimePlayed(Music m);
    [DllImport(Lib,CallingConvention=CC)] static extern byte IsMusicStreamPlaying(Music m);

    // A cue pass needs no window. Takes may still measure and recut meshes, but nothing is uploaded.
    sealed class LogView:Desktop {
        public LogView(TextWriter cues):base(cues){if(cues!=null)Load(File.ReadAllBytes(DataPath("folio.bytes")),File.ReadAllBytes(DataPath("vellum.bytes")));}
        protected override void Atlas(byte[] bytes){}
        protected override void Relief(byte[] rgba,int w,int h){}
        protected override void Pool(float[] texels,int n,float[] u){}
        protected override void Upload(string id,V[] pos,V[] norm,uint[] color){}
    }
    Desktop(TextWriter cues){cuesOnly=true;sheetOfCues=cues;}
    readonly TextWriter sheetOfCues;
    int printing;
    void Heard(string id,float volume,float pitch,float pan){
        if(Unseen || sheetOfCues==null)return;
        sheetOfCues.WriteLine(FormattableString.Invariant($"{printing} {id} {volume:0.###} {pitch:0.###} {pan:0.###}"));
    }
    static string DataFolder{get{
        string beside=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Data");
#if MACOS
        // An app bundle keeps its files apart from its programs, or it cannot be signed. The tests have no bundle.
        if(!Directory.Exists(beside))return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"../Resources/Data"));
#endif
        return beside;
    }}
    static string DataPath(string file)=>Path.Combine(DataFolder,file);
    static Target Surface(int w,int h,int format=13,bool depth=false){
        // RGBA16F for light, RGBA32F for the sum, RGBA8 only for ink and delivery.
        var t=new Target{id=rlLoadFramebuffer(),texture=new Tex{w=w,h=h,fmt=format,mips=1,id=rlLoadTexture(IntPtr.Zero,w,h,format,1)}};
        rlFramebufferAttach(t.id,t.texture.id,0,100,0);
        SetTextureFilter(t.texture,1);SetTextureWrap(t.texture,1);
        if(depth){
            t.depth=new Tex{w=w,h=h,fmt=19,mips=1,id=rlLoadTextureDepth(w,h,0)};
            rlFramebufferAttach(t.id,t.depth.id,100,100,0);
            SetTextureWrap(t.depth,1);
        }
        if(rlFramebufferComplete(t.id)==0)throw new Exception("Incomplete film target "+w+"x"+h);
        return t;
    }
    sealed class Pass {
        readonly Shader shader;
        readonly int[] loc;
        public Pass(string name,params string[] uniforms){
            shader=LoadShaderFromMemory(null,File.ReadAllText(DataPath("film"+name+".txt")));
            loc=Array.ConvertAll(uniforms,u=>GetShaderLocation(shader,u));
            if(Array.IndexOf(loc,-1)>=0)throw new Exception("Film shader failed to link: "+name);
        }
        public void Set(int i,params float[] values)=>SetShaderValueV(shader,loc[i],values,values.Length-1,1);
        public void Bind(int i,Target t)=>SetShaderValueTexture(shader,loc[i],t.texture);
        public void BindDepth(Target t)=>SetShaderValueTexture(shader,loc[1],t.depth);
        public void Begin(Target dest,bool add=false){
            BeginTextureMode(dest);
            if(add)BeginBlendMode(1);
            BeginShaderMode(shader);
        }
        public void Draw(Target src,Target dest){
            var a=src.texture;var b=dest.texture;
            DrawTexturePro(a,new Quad(0,0,a.w,-a.h),new Quad(0,0,b.w,b.h),new Mouse(),0,0xffffffff);
            EndShaderMode();EndBlendMode();EndTextureMode();
        }
        public void Close()=>UnloadShader(shader);
    }
    Pass gather,scatter,shafts,grade;
    Target scene,sum,beams,ink,glowInk,print;
    readonly Target[] octaves=new Target[6];
    void OpenFilm(int w,int h){
        gather=new Pass("Gather","lens","depthMap");
        scatter=new Pass("Scatter","kernel");
        shafts=new Pass("Shafts","source");
        grade=new Pass("Print","grade","edge","finish","lift","tint","mist","beams","letters","halo");
        scene=Surface(w,h,13,true);sum=Surface(w,h,10);
        print=Surface(w,h,7);ink=Surface(w,h,7);
        scale=Math.Min(w/1152f,h/648f);ox=(w-1152*scale)/2;oy=h/2f-360*scale;
        for(int i=0;i<octaves.Length;i++){
            w=Math.Max(1,w/2);h=Math.Max(1,h/2);octaves[i]=Surface(w,h);
            if(i==1){beams=Surface(w,h);glowInk=Surface(w,h);}
        }
    }
    void CloseFilm(){
        foreach(var t in octaves)UnloadRenderTexture(t);
        foreach(var t in new[]{scene,sum,beams,ink,glowInk,print})UnloadRenderTexture(t);
        gather.Close();scatter.Close();shafts.Close();grade.Close();
    }

    // Time strata, an aperture sunflower and a separately stratified pixel footprint.
    struct Tap {public float shift,u,v,x,y,angle;}
    static Tap[] Pattern(int n){
        var taps=new Tap[n];
        int stride=(int)Math.Round(n*.382);
        int Gcd(int a,int b)=>b==0?a:Gcd(b,a%b);
        while(Gcd(stride,n)!=1)stride++;
        var order=new int[n];var rng=new Random(113);
        for(int i=0;i<n;i++){
            int k=rng.Next(i+1);order[i]=order[k];order[k]=i;
        }
        for(int i=0;i<n;i++){
            int j=order[i];
            double r=n==1?0:Math.Sqrt((j+.5)/n),a=2.39996323*j;
            int row=(i*stride+n/2)%n;
            taps[i]=new Tap{shift=(i+.5f)*.5f/n,u=(float)(r*Math.Cos(a)),v=(float)(r*Math.Sin(a)),
                x=(i+.5f)/n-.5f,y=(row+.5f)/n-.5f,angle=(float)(i*2.39996323)};
        }
        return taps;
    }
    void Expose(int frame,Tap[] taps,bool raw){
        var pos=moon.p;float size=moon.size,phase=moon.phase;
        int w=scene.texture.w,h=scene.texture.h;
        BeginTextureMode(sum);ClearBackground(0);EndTextureMode();
        for(int i=0;i<taps.Length;i++){
            Tap t=taps[i];Sample(t.shift,t.u,t.v,i==0);
            if(i==0){
                ShotShades();
                if(Reflecting){
                    BeginTextureMode(probe);ClearBackground(Color(0x2b2a55));
                    BeginMode3D(new Camera{eye=Flip(ProbeEye),target=Flip(ProbeEye+P(0,1,0)),up=P(0,0,1),fov=140});
                    ShotMirror();EndMode3D();EndTextureMode();
                }
            }
            BeginTextureMode(scene);ClearBackground(Color(eye.y< -4?0x392447:0x747fc5));
            V axis=(glass.target-glass.eye).Unit;
            Pose basis=Pose.At(glass.eye,axis.Yaw,axis.Pitch).Roll(roll);
            BeginMode3D(new Camera{eye=Flip(eye),target=Flip(eye+axis),up=Flip(basis.y),fov=lens});
            // Parallel cameras and shifted frusta keep the entire focal plane still, even on a roll.
            Matrix projection=rlGetMatrixProjection();
            float focus=Math.Max(.04f,glass.focus);
            projection.c+=2*t.x/w-projection.a*t.u*glass.aperture/focus;
            projection.g+=2*t.y/h-projection.f*t.v*glass.aperture/focus;
            rlSetMatrixProjection(projection);
            Shot();EndMode3D();EndTextureMode();
            float radius=taps.Length<=1?0:glass.aperture*projection.f*h*.5f/(float)Math.Sqrt(taps.Length);
            gather.Begin(sum,true);gather.Set(0,radius,1/focus,1f/taps.Length,t.angle);gather.BindDepth(scene);gather.Draw(scene,sum);
        }
        // Grade, title and shaft origin belong to the central camera, independent of sample count.
        Sample(0,0,0,false);
        Develop(frame,raw);
        moon.p=pos;moon.size=size;moon.phase=phase;
    }
    void Blur(Target from,Target to,float radius,bool up=false,float threshold=0,float warmth=0){
        scatter.Begin(to,up);scatter.Set(0,radius,threshold,up?.82f:1,warmth);scatter.Draw(from,to);
    }
    void Develop(int frame,bool raw){
        var l=look;
        if(raw)l=new Look{exposure=1,saturation=1,contrast=1,tint=P(1,1,1)};
        float aspect=scene.texture.w/(float)scene.texture.h;
        V to=moon.p-eye;float z=to.Dot(dir);
        V right=Pose.At(eye,dir.Yaw,dir.Pitch).Roll(roll).x;
        float k=.5f/(float)Math.Tan(lens*Math.PI/360)/Math.Max(.001f,z);
        float x=.5f+k*to.Dot(right)/aspect,y=.5f+k*to.Dot(Upward);
        float reach=z>0 && x>=0 && x<=1 && y>=0 && y<=1?l.rays:0;
        Blur(sum,octaves[0],.88f,false,1);
        for(int i=1;i<octaves.Length;i++)Blur(octaves[i-1],octaves[i],1);
        shafts.Begin(beams);shafts.Set(0,x,y,reach,aspect);shafts.Draw(octaves[1],beams);
        for(int i=octaves.Length-1;i>0;i--)Blur(octaves[i],octaves[i-1],1.25f,true,0,i==3?1:0);

        BeginTextureMode(ink);ClearBackground(0);
        rlSetBlendFactorsSeparate(0x302,0x303,1,0x303,0x8006,0x8006);
        BeginBlendMode(7);Lettering();EndBlendMode();EndTextureMode();
        Blur(ink,octaves[1],1.5f);Blur(octaves[1],glowInk,1.6f);
        grade.Begin(print);
        grade.Set(0,l.exposure,l.bloom,l.saturation,l.contrast);
        grade.Set(1,l.vignette,l.aberration,l.grain,frame);
        grade.Set(2,l.flash,l.fade,l.bars,raw?1:0);
        grade.Set(3,l.lift.x,l.lift.y,l.lift.z);grade.Set(4,l.tint.x,l.tint.y,l.tint.z);
        grade.Bind(5,octaves[0]);grade.Bind(6,beams);grade.Bind(7,ink);grade.Bind(8,glowInk);
        grade.Draw(sum,print);
    }

    // Keep GPU readback a frame ahead of the pipe. Native writes avoid a 32 MiB managed copy at UHD.
    sealed class Pipe:IDisposable {
        [DllImport(GL)] static extern void glReadPixels(int x,int y,int w,int h,int fmt,int type,IntPtr data);
#if LINUX || MACOS
#if LINUX
        const string C="libc.so.6";
        [DllImport(GL)] static extern IntPtr glXGetProcAddressARB(string name);
        static IntPtr Find(string name)=>glXGetProcAddressARB(name);
#else
        const string C="/usr/lib/libSystem.dylib";
        static IntPtr Find(string name)=>NativeLibrary.GetExport(NativeLibrary.Load(GL),name);
#endif
        [DllImport(C,SetLastError=true)] static extern IntPtr write(int file,IntPtr p,IntPtr n);
        static int Put(IntPtr p,int n){
            while(true){
                int sent=(int)write(1,p,(IntPtr)n);
                if(sent>=0 || Marshal.GetLastWin32Error()!=4)return sent;   // 4: a signal interrupted it.
            }
        }
#else
        [DllImport(GL)] static extern IntPtr wglGetProcAddress(string name);
        [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int id);
        [DllImport("kernel32.dll",SetLastError=true)] static extern bool WriteFile(IntPtr file,IntPtr p,int n,out int written,IntPtr more);
        static readonly IntPtr output=GetStdHandle(-11);
        static IntPtr Find(string name)=>wglGetProcAddress(name);
        static int Put(IntPtr p,int n)=>WriteFile(output,p,n,out int sent,IntPtr.Zero)?sent:-1;
#endif
        delegate void Buffers(int n,uint[] ids);
        delegate void Bind(int target,uint id);
        delegate void Allocate(int target,IntPtr bytes,IntPtr p,int usage);
        delegate IntPtr Map(int target,int access);
        delegate byte Unmap(int target);
        static T Proc<T>(string name) where T:Delegate=>Marshal.GetDelegateForFunctionPointer<T>(Find("gl"+name));
        readonly Buffers delete=Proc<Buffers>("DeleteBuffers");
        readonly Bind bind=Proc<Bind>("BindBuffer");
        readonly Map map=Proc<Map>("MapBuffer");
        readonly Unmap unmap=Proc<Unmap>("UnmapBuffer");
        readonly uint[] ids=new uint[2];
        const int Pack=0x88eb;
        readonly int bytes;
        int sent,queued;
        public Pipe(int w,int h){
            bytes=checked(w*h*4);
            Proc<Buffers>("GenBuffers")(ids.Length,ids);
            var allocate=Proc<Allocate>("BufferData");
            foreach(uint id in ids){bind(Pack,id);allocate(Pack,(IntPtr)bytes,IntPtr.Zero,0x88e1);}
            bind(Pack,0);
        }
        public void Queue(Target source){
            rlEnableFramebuffer(source.id);
            bind(Pack,ids[queued++%ids.Length]);
            glReadPixels(0,0,source.texture.w,source.texture.h,0x80e1,0x1401,IntPtr.Zero);
            rlDisableFramebuffer();bind(Pack,0);
            if(queued-sent==ids.Length)Send();
        }
        void Send(){
            bind(Pack,ids[sent++%ids.Length]);
            IntPtr p=map(Pack,0x88b8);
            if(p==IntPtr.Zero)throw new IOException("Could not map the film readback buffer");
            try{
                for(int done=0;done<bytes;){
                    int n=Put(p+done,bytes-done);
                    if(n<=0)
                        throw new IOException("Frame pipe closed ("+Marshal.GetLastWin32Error()+")");
                    done+=n;
                }
            }finally{
                byte ok=unmap(Pack);bind(Pack,0);
                if(ok==0)throw new IOException("Damaged frame readback");
            }
        }
        public void Finish(){while(sent<queued)Send();}
        public void Dispose()=>delete(ids.Length,ids);
    }

    int NextTake(int frame){
        int cut=TakeStart(frame);
        while(frame<Reel.Frames && TakeStart(frame)==cut)frame++;
        return frame;
    }
    void PlayFilm(int start,int end,int samples,bool raw){
        string path=DataPath("trailer.ogg");
        Music music=default;
        if(File.Exists(path)){
            InitAudioDevice();
            if(IsAudioDeviceReady()!=0)music=LoadMusicStream(path);
        }
        music.loop=0;
        bool sound=music.frames>0,paused=false;
        var clock=new Stopwatch();
        var taps=Pattern(samples);
        int last=-1,frame=start;
        var picture=print.texture;
        SetTargetFPS(Reel.Fps);
        void Seek(int to){
            start=frame=to;last=-1;
            Roll(frame);Expose(frame,taps,raw);last=frame;
            if(sound){
                StopMusicStream(music);PlayMusicStream(music);
                if(start>0)SeekMusicStream(music,start/(float)Reel.Fps);
                UpdateMusicStream(music);
                if(paused)PauseMusicStream(music);
            }
            clock.Reset();if(!paused)clock.Start();
        }
        Seek(start);bool full=false;
        while(WindowShouldClose()==0){
            if(Key('F'))Fullscreen(full=!full);
            if(Key(32)){
                paused=!paused;
                if(paused){clock.Stop();if(sound)PauseMusicStream(music);}
                else {clock.Start();if(sound)ResumeMusicStream(music);}
            }
            if(Key(263))Seek(TakeStart(Math.Max(0,TakeStart(frame)-1)));
            if(Key(262)){int next=NextTake(frame);if(next<end)Seek(next);}
            if(!paused){
                if(sound){
                    UpdateMusicStream(music);
                    if(IsMusicStreamPlaying(music)==0)break;
                    frame=Math.Max(start,(int)(GetMusicTimePlayed(music)*Reel.Fps));
                }else frame=start+(int)(clock.Elapsed.TotalSeconds*Reel.Fps);
                if(frame>=end)break;
                if(frame>last){
                    while(last<frame)Roll(++last);
                    Expose(frame,taps,raw);
                }
            }
            BeginDrawing();ClearBackground(Color(0));
            int w=GetScreenWidth(),h=GetScreenHeight();
            float width=Math.Min(w,h*16f/9),height=width*9/16;
            DrawTexturePro(picture,new Quad(0,0,picture.w,-picture.h),new Quad((w-width)/2,(h-height)/2,width,height),new Mouse(),0,0xffffffff);
            EndDrawing();
        }
        if(sound){StopMusicStream(music);UnloadMusicStream(music);}
        if(IsAudioDeviceReady()!=0)CloseAudioDevice();
    }

    static void Trailer(string[] args){
        try{RunTrailer(args);}
        catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
    }
    static void RunTrailer(string[] args){
        bool Flag(string name)=>Array.IndexOf(args,name)>=0;
        string Option(string name,string other=null){
            int i=Array.IndexOf(args,name);
            if(i<0)return other;
            if(i+1==args.Length)throw new ArgumentException("Missing value for "+name);
            return args[i+1];
        }
        if(Flag("--cuts")){
            var edit=new LogView(null);
            for(int i=0;i<Reel.Frames;i=edit.NextTake(i))Console.WriteLine(i+" "+edit.TakeName(i));
            Console.WriteLine(Reel.Frames+" End");return;
        }
        string[] range=Option("--frames","0-"+Reel.Frames).Split('-');
        int start=int.Parse(range[0]),end=int.Parse(range[1]);
        if(range.Length!=2 || start<0 || start>=end || end>Reel.Frames)throw new ArgumentException("Bad frame range");
        if(Flag("--cues")){
            using(var file=File.CreateText(Option("--cues"))){
                var log=new LogView(file);
                for(log.printing=start;log.printing<end;log.printing++)log.Roll(log.printing);
            }
            return;
        }
        string stills=Option("--stills"),folder=Option("--out","trailer");
        bool record=Flag("--record"),live=!record && stills==null,raw=Flag("--no-post");
        string[] size=Option("--size",record?"3840x2160":live?"1280x720":"960x540").Split('x');
        int w=int.Parse(size[0]),h=int.Parse(size[1]);
        int samples=int.Parse(Option("--samples",record?"16":live?"1":"4"));
        if(w<=0 || h<=0 || samples<1)throw new ArgumentException("Invalid size or sample count");
        SetTraceLogLevel(record?7:4);SetConfigFlags(live?0x40u|4u:0x80u);
        InitWindow(live?w:320,live?h:180,"The Moon Is In A Bucket - Trailer");
        var view=new Desktop();view.OpenFilm(w,h);
        var taps=Pattern(samples);
        if(record){
            var timer=Stopwatch.StartNew();
            using(var pipe=new Pipe(w,h)){
                for(int frame=start;frame<end;frame++){
                    view.Roll(frame);view.Expose(frame,taps,raw);pipe.Queue(view.print);
                    if(frame==start && end-start>1)timer.Restart();
                }
                pipe.Finish();
            }
            Console.Error.WriteLine($"{start}-{end}  {w}x{h} x{samples}  {timer.Elapsed.TotalMilliseconds/Math.Max(1,end-start-1):0.0} ms/frame");
        }else if(stills!=null){
            Directory.CreateDirectory(folder);
            foreach(string n in stills.Split(',')){
                int frame=int.Parse(n);
                if(frame<0 || frame>=Reel.Frames)throw new ArgumentException("Invalid still "+n);
                view.Roll(frame);view.Expose(frame,taps,raw);
                var im=LoadImageFromTexture(view.print.texture);ImageFlipVertical(ref im);
                string path=Path.Combine(folder,frame.ToString("0000")+"_"+view.TakeName(frame)+".png");
                if(ExportImage(im,path)==0)throw new IOException("Cannot export "+path);
                UnloadImage(im);
            }
        }else view.PlayFilm(start,end,samples,raw);
        view.CloseFilm();view.Release();CloseWindow();
    }
}
