// Windows test player. Uses the Unity project's simulation, view, HUD and session code.
using System;
using System.Runtime.InteropServices;
using Pond;

partial class Desktop : View
{
    const string Lib="raylib.dll";
    [StructLayout(LayoutKind.Sequential)]
    struct Camera { public V eye,target,up; public float fov; public int type; }
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void InitWindow(int w,int h,string name);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void CloseWindow();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern byte WindowShouldClose();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void SetTargetFPS(int fps);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void SetExitKey(int key);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void BeginDrawing();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void EndDrawing();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void ClearBackground(uint c);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void BeginMode3D(Camera cam);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void EndMode3D();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern byte IsKeyDown(int key);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern byte IsKeyPressed(int key);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern byte IsMouseButtonDown(int button);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern byte IsMouseButtonPressed(int button);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int GetCharPressed();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern float GetFrameTime();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void DisableCursor();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void EnableCursor();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern byte IsWindowFocused();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern Mouse GetMouseDelta();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void SetConfigFlags(uint flags);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int GetScreenWidth();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int GetScreenHeight();
    [StructLayout(LayoutKind.Sequential)]struct Mouse{public float x,y;}
    static V Flip(V p)=>P(p.x,p.y,-p.z);
    static uint Color(int c)=>0xff000000u | (uint)((c>>16)|(c&0xff00)|((c&255)<<16));
    float scale,ox,oy;
    static bool Key(int code)=>IsKeyPressed(code)!=0;
    static int Held(int code)=>IsKeyDown(code)!=0?1:0;
    static Keys Read(){
        Mouse d=GetMouseDelta();int ch=GetCharPressed();
        return new Keys{controller=Key('P'),host=Key('H'),join=Key('J'),menu=Key(256),help=Key(258),roll=Key('N'),
            replay=Key('R'),back=Key(259),digit=ch>=48 && ch<=57?ch-47:0,
            focus=IsWindowFocused()!=0,click=IsMouseButtonPressed(0)!=0,dx=d.x*.15f,dy=-d.y*.15f,
            controls=new Orders{x=Held('D')-Held('A'),z=Held('W')-Held('S'),attack=IsMouseButtonDown(0)!=0,
                dig=IsMouseButtonDown(1)!=0,build=Key('B'),use=Key('E'),upgrade=Key('U'),crank=Held('F')==1,drop=Key('Q')}};
    }
    [DllImport(Lib,CallingConvention=CC)] static extern void rlDrawRenderBatchActive();
    public void Draw(Play app,int shot=-1){
        scale=Math.Min(GetScreenWidth()/1152f,GetScreenHeight()/720f);
        ox=(GetScreenWidth()-1152*scale)/2;oy=(GetScreenHeight()-720*scale)/2;
        if(audio){
            UpdateMusicStream(music);
            if(Key('M')){muted=!muted;SetMasterVolume(muted?0:1);}
        }
#if REEL
        Prepare(app,1f/30);
#else
        Prepare(app,GetFrameTime());
#endif
        BeginDrawing();ClearBackground(Color(eye.y< -4?0x392447:0x747fc5));
        BeginMode3D(new Camera{eye=Flip(eye),target=Flip(eye+dir),up=P(0,1,0),fov=65});
        Scene(app);EndMode3D();
        Hud(app);
#if REEL
        CaptureFrame();
#endif
        if(shot>=0){rlDrawRenderBatchActive();TakeScreenshot("shot"+shot+".png");}EndDrawing();
    }
    [DllImport(Lib,CallingConvention=CC)] static extern void SetTraceLogLevel(int level);
    public static Desktop TestWindow(){
        SetTraceLogLevel(4);
        SetConfigFlags(0x80u);
        InitWindow(640,400,"Moon pair test");
        return new Desktop();
    }
    public static void EndTest()=>CloseWindow();
    static void Review(Play game,int frame){
        if(frame==0)return;
        Night s=game.s;
        if(frame==10){game.eye=Grove.Cell(0,1).Up(1.52f);game.dir=V.Aim(-s.g.side*28,-4);}
        if(frame==13){game.eye=new V(2,1.6f,1);game.dir=V.Aim(-147,-6);}
        if(frame==19||frame==21){
            s.foes.Clear();s.result=0;s.time=286;
            for(int i=0;i<13;i++){
                var f=new Pest{id=i,kind=i==4?2:i%3==0?1:0,z=7+i*1.16f,lane=i%2};
                f.hp=f.Max;s.foes.Add(f);
            }
            s.gates[0]=s.gates[1]=100;
            s.mount=0;game.eye=s.g.sling.Up(2.24f);game.dir=V.Aim(frame==19?0:-32,-6);
        }
        if(frame==22){
            s.mount=-1;s.count=2;s.players[1].pos=Grove.Dock;s.players[1].yaw=0;
            s.carrier=1;s.turnip=Grove.Dock;game.eye=new V(1,1.6f,-5.9f);game.dir=V.Aim(174,-7);
        }
        if(frame==28){s.result=1;s.rise=.56f;game.eye=new V(5,2,-7);game.dir=(new V(0,7,0)-game.eye).Unit;}
    }
    static void Main(string[] args){
        bool review=Array.IndexOf(args,"--review")>=0;
        bool smoke=review||Array.IndexOf(args,"--smoke")>=0;
        SetConfigFlags(4u|0x40u|(smoke?0x80u:0));
        InitWindow(1280,800,"The Moon Is In A Bucket");
        SetTargetFPS(60);SetExitKey(0);
        using(var game=new Play()){
            Desktop view=new Desktop(!smoke||Array.IndexOf(args,"--audio")>=0);bool locked=false;
            if(review)game.seed=205;
            int n=0;
            while(WindowShouldClose()==0){
                Keys k=smoke?new Keys{focus=true,host=n==1}:Read();
                game.Frame(k,GetFrameTime());
                if(!smoke && game.CaptureMouse!=locked){
                    locked=game.CaptureMouse;if(locked)DisableCursor();else EnableCursor();
                }
                if(smoke && n==8)game.s.players[0].pos=Grove.Cell(0,1);
                if(smoke && n==16)game.s.players[0].pos=new V(-1,0,-4);
                if(smoke && n==17)game.s.time=280;
                if(smoke && n==24)game.s.result=1;
                if(review)Review(game,n);
                view.Draw(game,review && (n==0||n==4||n==10||n==13||n==19||n==21||n==22||n==25||n==28)?n:-1);
                if(smoke && ++n==32){Console.WriteLine("PASS desktop menu, surface, mine, peak, outcome");break;}
            }
            view.Release();
        }
        CloseWindow();
    }
}
