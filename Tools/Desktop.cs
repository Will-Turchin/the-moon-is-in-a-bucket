// Windows and Linux player. LINUX is defined by Tools/Linux/MoonBucket.csproj.
// Uses the Unity project's simulation, view, HUD and session code.
using System;
using System.Runtime.InteropServices;
using Pond;

partial class Desktop : View
{
    const string Lib="raylib";               // raylib.dll or libraylib.so.
#if LINUX
    const string GL="libGL.so.1";
#else
    const string GL="opengl32.dll";
#endif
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
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern Mouse GetMousePosition();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern float GetFrameTime();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void DisableCursor();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void EnableCursor();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern byte IsWindowFocused();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern Mouse GetMouseDelta();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern void SetConfigFlags(uint flags);
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int GetScreenWidth();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern int GetScreenHeight();
    [DllImport(Lib,CallingConvention=CallingConvention.Cdecl)] static extern IntPtr GetClipboardText();
    [StructLayout(LayoutKind.Sequential)]struct Mouse{public float x,y;}
    static V Flip(V p)=>P(p.x,p.y,-p.z);
    static uint Color(int c)=>0xff000000u | (uint)((c>>16)|(c&0xff00)|((c&255)<<16));
    float scale=1,ox,oy;
    [DllImport(Lib,CallingConvention=CC)] static extern int GetKeyPressed();
    [DllImport(Lib,CallingConvention=CC)] static extern void ToggleBorderlessWindowed();
    // Settings gives mouse buttons the codes from 1.
    static bool Key(int code)=>code<8?IsMouseButtonPressed(code-1)!=0:IsKeyPressed(code)!=0;
    static bool Held(int code)=>code<8?IsMouseButtonDown(code-1)!=0:IsKeyDown(code)!=0;
    static Keys Read(Settings settings,float scale,float ox,float oy){
        Mouse d=GetMouseDelta(),m=GetMousePosition();int ch=GetCharPressed(),any=GetKeyPressed();
        for(int i=5;i>0;i--)if(Key(i))any=i;
        var k=new Keys{close=WindowShouldClose()!=0,accept=Key(257)||Key(335),confirm=Key(257)||Key(335)||Key(32),menu=Key(256),mouseX=(m.x-ox)/scale,mouseY=(m.y-oy)/scale,
            back=Key(259),typed=(char)ch,paste=(Held(341)||Held(345)) && Key('V')?Marshal.PtrToStringAnsi(GetClipboardText()):null,digit=ch>=48 && ch<=57?ch-47:0,
            pressed=any,drag=Held(1),focus=IsWindowFocused()!=0,click=Key(1),dx=d.x*.15f,dy=-d.y*.15f};
        settings.Read(ref k,Key,Held);
        return k;
    }
    [DllImport(Lib,CallingConvention=CC)] static extern void rlDrawRenderBatchActive();
    public void Draw(Play app,int shot=-1){
        scale=Math.Min(GetScreenWidth()/1152f,GetScreenHeight()/720f);
        ox=(GetScreenWidth()-1152*scale)/2;oy=(GetScreenHeight()-720*scale)/2;
#if REEL
        Prepare(app,1f/30);
#else
        Prepare(app,GetFrameTime());
#endif
        if(audio)SetMasterVolume(settings.Master);
        BeginDrawing();Shades(app);ClearBackground(Color(eye.y< -4?0x392447:0x747fc5));
        if(Reflecting){
            BeginTextureMode(probe);ClearBackground(Color(0x2b2a55));
            BeginMode3D(new Camera{eye=Flip(ProbeEye),target=Flip(ProbeEye+P(0,1,0)),up=P(0,0,1),fov=140});
            Reflect(app);EndMode3D();EndTextureMode();
        }
        BeginMode3D(new Camera{eye=Flip(eye),target=Flip(eye+dir),up=P(0,1,0),fov=lens});
        Scene(app);EndMode3D();
        hudHeight=GetScreenHeight()/scale;Hud(app);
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
        if(frame==6){
            s.players[0].pos=s.g.sling+new V(0,0,-2.3f);game.eye=s.players[0].Eye;
        }
        if(frame==11){
            s.players[0].bag=s.PackSize;game.fullPulse=.84f;game.dir=V.Aim(-90*s.g.side);
        }
        if(frame==14){game.help=true;game.researchPage=false;game.fullPulse=0;}
        if(frame==15){game.help=false;s.players[0].bag=0;}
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
        if(frame==15 || frame==18 || frame==23 || frame==26){
            int level=frame==18?3:2;
            s.players[0].pos=Grove.Cell(0,1,level);
            game.eye=s.players[0].Eye;
            game.dir=V.Aim(frame==23?0:frame==26?-85:level==2?70:10,-5);
            if(frame==23 || frame==26){
                s.result=0;s.carrier=-1;s.players[0].bag=0;
                if(frame==26)s.rock[s.g.Tile(-1,1,2)]=0;
            }
            s.tech=(1<<8)|(1<<17);
        }
        if(frame==27){
            s.result=0;s.foes.Clear();s.count=2;s.carrier=-1;
            s.players[1].pos=new V(1.8f,0,6);s.players[1].yaw=193;
            for(int i=0;i<4;i++){
                var f=new Pest{kind=i,id=2,lane=i==2?1:0,z=i==2?9:4.5f+i*1.45f,cast=.61f};
                s.foes.Add(f);
            }
            s.foes.Add(new Pest{kind=Pest.Bird,lane=1,age=5.86f});
            s.players[0].pos=new V(-5,0,1);game.eye=s.players[0].Eye;game.dir=V.Aim(24,2);
        }
        if(frame==28){s.result=1;s.rise=.56f;game.eye=new V(5,2,-7);game.dir=(new V(0,7,0)-game.eye).Unit;}
    }
    // Renders the research tree in the states a player meets, without opening a visible window.
    static void ReviewResearch(){
        SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"Research review");
        var view=new Desktop();
        using(var game=new Play{seed=205}){
            void Shot(int n,int stone,int select,int hover=-1,int count=1,int freight=0,params int[] owned){
                var s=game.s=new Night(205){stone=stone,count=count,freight=freight,time=60};
                game.help=game.researchPage=true;game.eye=s.players[0].Eye;game.dir=V.Aim(0);
                view.Draw(game);
                foreach(int i in owned)s.tech|=1<<i;
                game.selectedTech=select;game.hoverTech=hover;
                for(float end=view.clock+1;view.clock<end;)view.Draw(game);   // Let the purchase flash settle.
                view.Draw(game,n);
            }
            Shot(100,4,0);
            Shot(101,22,17,-1,1,12,8,0);
            Shot(102,9,12,3,1,0,8,2,6);
            Shot(103,60,10,-1,2,0,8,9,10,0,1,2,3,15);
            Shot(104,40,18,-1,1,0,10);
            Shot(105,3,16,-1,2,0,0);
            Shot(107,25,4,-1,1,0,8);Shot(108,25,4,9,1,0,8);
            Shot(106,0,17,-1,2,0,0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18);
        }
        view.Release();CloseWindow();
    }
    // Renders the witches' house from a standing witch's height in every room.
    static void ReviewHouse(){
        SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"House review");
        var view=new Desktop();
        using(var game=new Play{seed=205}){
            var s=game.s=new Night(205){time=60};
            for(int i=0;i<4;i++)s.foes.Add(new Pest{id=i,kind=i%3,lane=i%2,z=9+i*2,hp=20});
            void Shot(int n,float x,float z,float yaw,float pitch,float feet=House.Floor,float wait=1.2f){
                s.players[0].pos=House.At+new V(x,feet,z);game.eye=s.players[0].Eye;game.dir=V.Aim(yaw,pitch);
                if(game.scope){game.eye=Play.ScopeEye;game.dir=(new V(0,1,0)-game.eye).Unit;}
                for(float end=view.clock+wait;view.clock<end;)view.Draw(game);
                view.Draw(game,n);
            }
            Shot(200,2.5f,9.5f,195,4,0);
            s.touch[House.Door]++;Shot(201,.2f,7.4f,181,2,0);
            Shot(202,.6f,4.1f,190,2);Shot(203,-.2f,3.4f,235,-6);Shot(204,-1.6f,3.2f,285,-12);Shot(205,1.1f,-1.2f,205,4);
            Shot(206,3.3f,1.6f,75,-12);Shot(207,1.4f,-1.7f,140,0);Shot(208,2.2f,2.6f,185,24,1.2f);
            s.touch[House.Shelf]++;s.touch[House.MusicBox]++;Shot(209,2.9f,-1.8f,180,-4);Shot(210,2.4f,-3.9f,100,-10);
            Shot(211,1.9f,-1.1f,235,-14,House.Loft);s.touch[House.Trunk]++;Shot(212,1.1f,-2.0f,140,-14,House.Loft);
            game.found=Lore.All&~8;Shot(213,-.8f,-.9f,15,-4,House.Loft);Shot(214,3.4f,3.5f,330,-8);
            s.touch[House.Cat]++;s.touch[House.Cauldron]++;s.touch[House.Hearth]++;Shot(215,-1.8f,-2.3f,300,-28,House.Floor,.8f);Shot(216,-1.4f,.9f,265,-4,House.Floor,2);
            game.page=11;game.pageAge=1;Shot(217,2.4f,-3.9f,100,-10);game.page=1;Shot(218,3.3f,1.6f,75,-12);game.page=-1;
            game.scope=true;Shot(219,1.5f,-1.4f,100,30,House.Loft);game.scope=false;
            Shot(220,-1.4f,3.6f,20,2);game.help=true;Shot(221,0,3,0,0);
        }
        view.Release();CloseWindow();
    }
    // Every mine floor untouched, partly dug, and on the map with and without Vein Sense.
    static void ReviewMine(){
        SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"Mine review");
        var view=new Desktop();
        using(var game=new Play{seed=205}){
            for(int level=1;level<=Grove.Levels;level++){
                var s=game.s=new Night(205){time=60,lift=level*Grove.Depth,goal=level*Grove.Depth};int n=490+level*10;
                void Shot(V from,V at){
                    V d=at-from;game.eye=from;game.dir=d.Unit;s.players[0].pos=from.Up(-1.52f);s.players[0].yaw=d.Yaw;
                    for(int i=0;i<3;i++)view.Draw(game);
                    view.Draw(game,n++);
                }
                V In(float x,float z)=>Grove.Cell(0,0,level).Up(1.52f)+new V(4*x,0,4*z);
                int side=s.g.rocks[s.g.Tile(1,1,level)].Matrix?-1:1;
                Shot(In(0,.6f),In(0,2));Shot(In(-side*.3f,1),In(side,1));
                Shot(In(0,0).Up(6),In(0,4));
                for(int z=2;z<=5;z++)s.rock[s.g.Tile(0,z,level)]=0;
                for(int x=1;x<=3;x++)s.rock[s.g.Tile(x*side,3,level)]=0;
                Shot(In(0,2),In(side*.5f,5));Shot(In(side*3,3),In(0,3));
                // Beside flecked stone, if this tunnel met any.
                for(int i=0;i<s.rock.Length;i++){
                    Rock r=s.g.rocks[i];if(r.level!=level || s.rock[i]<=0 || s.Fleck(i)<0 || !s.Exposed(i) || r.x!=side || r.z<2)continue;
                    Shot(In(0,r.z),In(r.x,r.z));break;
                }
                game.help=true;Shot(In(0,2),In(0,5));s.tech=1<<8|1<<9;Shot(In(0,2),In(0,5));game.help=false;
                if(level>1)continue;
                int frames=0;var watch=System.Diagnostics.Stopwatch.StartNew();
                while(watch.ElapsedMilliseconds<1500){view.Draw(game);frames++;}
                Console.WriteLine("Mine view "+(1500f/frames).ToString("0.00")+" ms a frame");
            }
        }
        view.Release();CloseWindow();
    }
    // Looks up the lanes from the places most likely to give a lair away, then follows one lane back to it.
    static void ReviewLanes(){
        SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"Lane review");
        var view=new Desktop();
        using(var game=new Play{seed=205}){
            var s=game.s=new Night(205){time=60};
            void Shot(int n,V from,V at){
                V d=at-from;game.eye=from;game.dir=d.Unit;s.players[0].pos=from.Up(-1.52f);
                for(int i=0;i<3;i++)view.Draw(game);
                view.Draw(game,n);
            }
            // One of each at the end of both lanes, then the same crowd strung out along the walk in.
            void Crowd(float from,float step){
                s.foes.Clear();
                for(int i=0;i<8;i++){
                    var f=new Pest{id=i,kind=i/2==2?Pest.Witch:i/2==3?0:i/2,lane=i%2,z=from-i/2*step,hp=500,cast=2};
                    s.foes.Add(f);
                }
            }
            V Lair(int l)=>s.g.Path(l,Pest.Far).Up(1.5f);
            V[] posts={new V(0,1.52f,-3),new V(0,1.52f,20),new V(0,2.6f,39),new V(-17,2.6f,37),new V(17,2.6f,37),new V(-13,6.2f,-4)};
            for(int k=0;k<2;k++){
                Crowd(k==0?Pest.Far:60,k==0?1:7);
                for(int i=0;i<posts.Length;i++)for(int l=0;l<2;l++)Shot(400+k*20+i*2+l,posts[i],Lair(l));
            }
            for(int l=0;l<2;l++){Crowd(42,4);Shot(447+l,new V(0,1.52f,2),s.g.Path(l,30).Up(1.5f));}
            s.foes.Clear();
            for(int i=0;i<6;i++){float z=32+i*8;V p=s.g.Path(1,z);Shot(440+i,p.Up(1.9f),s.g.Path(1,z+5).Up(1.4f));}
            Shot(446,new V(0,60,20),new V(0,0,56));
            int frames=0;var watch=System.Diagnostics.Stopwatch.StartNew();
            game.eye=new V(0,1.52f,-3);game.dir=V.Aim(0);
            while(watch.ElapsedMilliseconds<1500){view.Draw(game);frames++;}
            Console.WriteLine("North view "+(1500f/frames).ToString("0.00")+" ms a frame");
        }
        view.Release();CloseWindow();
    }
    // The hearth from kindling to coals, and what its light does in the house and out of the windows.
    static void ReviewFire(){
        SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"Fire review");
        var view=new Desktop();
        using(var game=new Play{seed=205}){
            var s=game.s=new Night(205){time=20,count=2};s.players[1].pos=new V(9,0,20);
            void Shot(int n,float x,float z,float yaw,float pitch,float feet=House.Floor,float wait=.35f){
                s.players[0].pos=House.At+new V(x,feet,z);s.players[0].yaw=yaw;game.eye=s.players[0].Eye;game.dir=V.Aim(yaw,pitch);
                for(float end=view.clock+wait;view.clock<end;)view.Draw(game);
                view.Draw(game,n);
            }
            Shot(240,-1.9f,.6f,258,-16,House.Floor,1);for(int i=1;i<4;i++)Shot(240+i,-1.9f,.6f,258,-16,House.Floor,.12f);
            Shot(244,.9f,-.6f,276,-6);Shot(245,-2.6f,0,90,-10);
            s.players[1].pos=House.At+new V(-2.5f,House.Floor,-.45f);s.players[1].yaw=275;Shot(246,-2.2f,3.1f,140,-12);s.players[1].pos=new V(9,0,20);
            Shot(247,-1.9f,2.9f,170,-22);
            Shot(248,4.6f,10.5f,212,2,0);Shot(249,-8.4f,9.5f,152,24,0,3);s.touch[House.Door]++;Shot(250,1.4f,10.8f,187,0,0,.8f);
            s.touch[House.Hearth]++;Shot(251,-1.9f,.6f,258,-16,House.Floor,1.2f);Shot(252,-1.9f,.6f,258,-16,House.Floor,2.4f);
            s.touch[House.Hearth]++;Shot(253,-1.9f,.6f,258,-16,House.Floor,.7f);
            int frames=0;var watch=System.Diagnostics.Stopwatch.StartNew();
            while(watch.ElapsedMilliseconds<1500){view.Draw(game);frames++;}
            Console.WriteLine("Hearth view "+(1500f/frames).ToString("0.00")+" ms a frame");
        }
        view.Release();CloseWindow();
    }
    // Every title page, then both sides of a lobby and the notices a partner causes.
    static void ReviewMenu(){
        SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"Menu review");
        var view=new Desktop();var still=new Keys{focus=true};
        int port=int.Parse(Environment.GetEnvironmentVariable("MOON_TEST_PORT")??"27963");
        using(var game=new Play{seed=205})using(var guest=new Play()){
            void Shot(int n,Play app){for(float end=view.clock+.6f;view.clock<end;)view.Draw(app);view.Draw(app,n);}
            void Run(int frames){for(int i=0;i<frames;i++){game.Frame(still,1f/60);guest.Frame(still,1f/60);System.Threading.Thread.Sleep(2);}}
            Shot(300,game);
            game.menu.Open(TitleMenu.Page.Solo,1);game.menu.editing=true;game.menu.cursor=3;Shot(301,game);
            game.menu.Open(TitleMenu.Page.Multiplayer);Shot(302,game);
            game.options.Open();Shot(303,game);game.options.Shut(game.settings);game.menu.Open(TitleMenu.Page.Quit);Shot(304,game);
            game.HostAt(()=>new TcpGate(port,false));Shot(305,game);
            guest.Start(true,port);Run(20);Shot(306,game);Shot(307,guest);
            guest.LeaveLobby();Run(20);Shot(308,game);
            game.Begin();Run(20);guest.Start(true,port);Run(20);Shot(309,game);
            guest.LeaveLobby();Run(20);Shot(310,game);
        }
        view.Release();CloseWindow();
    }
    // The Settings screen in the states a player meets.
    static void ReviewSettings(){
        SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"Settings review");
        var view=new Desktop();
        using(var game=new Play{seed=205}){
            var set=game.settings;var o=game.options;
            void Shot(int n){for(int i=0;i<3;i++)view.Draw(game);view.Draw(game,n);}
            Shot(300);
            o.Open();Shot(301);
            set.master=70;set.music=35;set.sensitivity=145;set.invertY=true;set.musicOff=true;o.row=Options.Sensitivity;Shot(302);
            o.row=Options.FirstKey+(int)Act.Jump;o.waiting=(int)Act.Jump;Shot(303);o.waiting=-1;
            o.note=set.Bind(Act.Jump,'E');set.Bind(Act.Crank,341);set.Bind(Act.Cast,2);set.Bind(Act.Forward,265);Shot(304);
            o.row=Options.Reset;o.sure=true;o.note="";Shot(305);
            var s=game.s=new Night(205){time=5};game.eye=s.players[0].Eye;game.dir=V.Aim(0);Shot(306);
            o.Shut(set);game.pause=true;game.link=new Link();Shot(307);
            game.pause=false;Shot(308);
            set.Bind(Act.Left,263);set.Bind(Act.Back,264);set.Bind(Act.Right,262);Shot(309);
        }
        view.Release();CloseWindow();
    }
    // The title and outcome with each kind of save, using files in a temporary folder.
    static void ReviewSaves(){
        SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"Saves review");
        var view=new Desktop();
        string folder=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"MoonBucketReview"+System.Diagnostics.Process.GetCurrentProcess().Id);
        void Shot(int n,Action<Play> set){
            using(var game=new Play{seed=205}){
                game.Remember(new Saves(folder));set(game);
                for(float end=view.clock+.5f;view.clock<end;)view.Draw(game);
                view.Draw(game,n);
            }
        }
        Shot(300,g=>{});
        var store=new Saves(folder);
        store.SaveRun(new Run{night=new Night(4207){time=187,stone=9}});Shot(301,g=>{});
        store.Finish(new Best(new Night(205){result=1,time=323,hp=168,kills=110}),false);
        store.Finish(new Best(new Night(206){result=-1,time=291,kills=74}),true);Shot(302,g=>{});
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder,"night.sav"),"not a night");Shot(303,g=>{});
        Shot(304,g=>{g.s=new Night(205){result=1,rise=1,kills=118,hp=188};g.newBest=true;g.eye=new V(6,2,-8);g.dir=(new V(0,13,0)-g.eye).Unit;});
        System.IO.Directory.Delete(folder,true);
        view.Release();CloseWindow();
    }
#if LINUX
    [DllImport(Lib,CallingConvention=CC)] static extern Image LoadImage(string path);
    [DllImport(Lib,CallingConvention=CC)] static extern void SetWindowIcon(Image image);
    [DllImport(Lib,CallingConvention=CC)] static extern byte IsGamepadAvailable(int pad);
    [DllImport(Lib,CallingConvention=CC)] static extern byte IsGamepadButtonDown(int pad,int button);
    [DllImport(Lib,CallingConvention=CC)] static extern float GetGamepadAxisMovement(int pad,int axis);
    static void WindowIcon(){
        var icon=LoadImage(DataPath("../icon.png"));
        if(icon.bytes==IntPtr.Zero)return;
        SetWindowIcon(icon);UnloadImage(icon);
    }
    // raylib button for each XInput bit from 1 up: D-pad, Start, Back, stick clicks, bumpers, two unused, A, B, X, Y.
    static readonly int[] buttons={1,3,4,2,15,13,16,17,9,11,0,0,7,6,8,5};
    // raylib reads controllers in the background too, as XInput does on Windows.
    static uint ReadPad(uint index,out Pad.State state){
        state=new Pad.State();int pad=(int)index;
        if(IsGamepadAvailable(pad)==0)return 1167;
        for(int i=0;i<16;i++)if(buttons[i]!=0 && IsGamepadButtonDown(pad,buttons[i])!=0)state.buttons|=(ushort)(1<<i);
        short Stick(int axis,int sign)=>(short)(Math.Max(-1,Math.Min(1,GetGamepadAxisMovement(pad,axis)))*32767*sign);
        byte Trigger(int axis)=>(byte)((Math.Max(-1,Math.Min(1,GetGamepadAxisMovement(pad,axis)))+1)*127.5f);
        state.lx=Stick(0,1);state.ly=Stick(1,-1);state.rx=Stick(2,1);state.ry=Stick(3,-1);
        state.leftTrigger=Trigger(4);state.rightTrigger=Trigger(5);
        return 0;
    }
#else
    [DllImport(Lib,CallingConvention=CC)] static extern IntPtr GetWindowHandle();
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string name);
    [DllImport("user32.dll")] static extern IntPtr LoadImageW(IntPtr module,IntPtr name,uint type,int w,int h,uint flags);
    [DllImport("user32.dll")] static extern IntPtr SendMessageW(IntPtr window,uint message,IntPtr which,IntPtr value);
    // raylib gives its window a blank icon. Use the one built into the executable.
    static void WindowIcon(){
        for(int big=0;big<2;big++){
            IntPtr icon=LoadImageW(GetModuleHandleW(null),(IntPtr)32512,1,big==1?48:20,big==1?48:20,0);
            if(icon!=IntPtr.Zero)SendMessageW(GetWindowHandle(),0x80,(IntPtr)big,icon);
        }
    }
#endif
    static void Main(string[] args){
        if(Array.IndexOf(args,"--saves")>=0){ReviewSaves();return;}
        if(Array.IndexOf(args,"--menu")>=0){ReviewMenu();return;}
        if(Array.IndexOf(args,"--settings")>=0){ReviewSettings();return;}
        if(Array.IndexOf(args,"--fire")>=0){ReviewFire();return;}
        if(Array.IndexOf(args,"--lanes")>=0){ReviewLanes();return;}
        if(Array.IndexOf(args,"--mine")>=0){ReviewMine();return;}
        if(Array.IndexOf(args,"--house")>=0){ReviewHouse();return;}
        if(Array.IndexOf(args,"--research")>=0){ReviewResearch();return;}
        if(Array.IndexOf(args,"--trailer")>=0){Trailer(args);return;}
        bool review=Array.IndexOf(args,"--review")>=0;
        bool smoke=review||Array.IndexOf(args,"--smoke")>=0;
        SetConfigFlags(4u|0x40u|0x100u|(smoke?0x80u:0));
        InitWindow(1280,800,"The Moon Is In A Bucket");
        WindowIcon();
#if LINUX
        Pad.Native=ReadPad;
#endif
        SetTargetFPS(60);SetExitKey(0);
        using(var game=new Play{settings=smoke?new Settings():Settings.Load()}){
            Desktop view=new Desktop(!smoke||Array.IndexOf(args,"--audio")>=0);bool locked=false,full=false;
            if(review)game.seed=205;
            game.cinematics=true;game.smooth=true;
            if(!smoke)game.Remember(new Saves());
            int n=0;
            while(!game.quit){
                if(full!=game.settings.fullscreen){full=!full;ToggleBorderlessWindowed();}
                // Exercise both audio backends' shared state changes without
                // taking the host port from a running game.
                if(!smoke)game.Frame(Read(game.settings,view.scale,view.ox,view.oy),GetFrameTime());
                else if(n>0){
                    if(n==1 || n==30)game.s=new Night(game.seed);
                    var night=game.s;
                    if(n==2)game.opening=2.2f;
                    if(n==3)game.opening=8;
                    if(n==4)game.opening=-1;
                    if(n==5)night.time=34;
                    if(n==8)night.players[0].pos=Grove.Cell(0,1);
                    if(n==10)night.Tick(new Orders{attack=true},default,1f/60);
                    if(!review && (n==11 || n==14)){
                        int level=n==11?2:3;
                        night.players[0].pos=Grove.Cell(0,1,level);
                        night.lift=night.goal=level*Grove.Depth;
                    }
                    if(n==16){night.players[0].pos=new V(-1,0,-4);night.time=178;}
                    if(n==17)night.time=280;
                    if(n==12){game.help=true;game.researchPage=true;game.s.stone=200;}
                    if(n==14){game.help=false;game.researchPage=false;}
                    if(n==24)night.result=1;
                    if(n==31){night.result=-1;game.ending=5;}
                    game.eye=night.players[0].Eye;game.dir=V.Aim(0);
                }
                if(!smoke && game.CaptureMouse!=locked){
                    locked=game.CaptureMouse;if(locked)DisableCursor();else EnableCursor();
                }
                if(review)Review(game,n);
                view.Draw(game,review && (n==0||n==4||n==6||n==11||n==14||n==15||n==18||n==23||n==26||n==10||n==13||n==19||n==21||n==22||n==25||n==27||n==28)?n:-1);
                if(smoke && ++n==32){Console.WriteLine("PASS desktop menu, films, surface, research board, mine, peak, outcome");break;}
            }
            view.Release();
        }
        CloseWindow();
    }
}
