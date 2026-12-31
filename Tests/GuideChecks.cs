using System;
using Pond;

// Plays the guided night from the title screen through the ordinary input path,
// once with keyboard and mouse and once with a synthetic XInput pad.
partial class Desktop
{
    static void Guided(string only){
        SetTraceLogLevel(7);SetConfigFlags(0x80u|0x20u);InitWindow(1280,800,"Guided night review");
        var view=new Desktop();
        GuideChecks.Look=(game,n)=>{
            for(int i=0;i<24;i++)view.Draw(game);     // A paused night stops the view clock.
            view.Draw(game,n);
        };
        GuideChecks.Run(only);
        GuideChecks.Look=null;view.Release();CloseWindow();
    }
    public static void ReviewGuide(string only)=>Guided(only);
}
class GuideChecks
{
    public static Action<Play,int> Look;
    const float Dt=1f/60;
    const ushort Up=1,Down=2,Right=8,Back=32,LB=256,A=4096,B=8192,X=16384,Y=32768;
    readonly bool usePad;
    readonly Play game;
    Pad.State pad;
    int frames,shot;
    Night S=>game.s;
    Goblin Me=>S.players[0];
    static void Verify(bool ok,string what){if(!ok)throw new Exception("guided night: "+what);}
    GuideChecks(bool usePad){
        this.usePad=usePad;shot=usePad?330:300;
        game=new Play{cinematics=true,seed=4321,pad=new Pad((uint i,out Pad.State state)=>{state=pad;return usePad&&i==0?0u:1167u;})};
    }
    static short Stick(float v)=>(short)(Math.Abs(v)<.001f?0:Math.Sign(v)*(.2f+.8f*Math.Min(1,Math.Abs(v)))*32767);
    // One frame of play. The pad turns at its real speed, so it takes a while to face something.
    void Do(Orders c,bool aim=true,Keys k=default){
        float dx=aim?(c.yaw-game.yaw+540)%360-180:0,dy=aim?c.pitch-game.pitch:0;
        if(dx<-180)dx+=360;
        if(usePad){
            ushort b=(ushort)((c.use?A:0)|(c.drop?B:0)|(c.build?X:0)|(c.upgrade?Y:0)|(k.techPage?Up:0)|(k.menu?Down:0)|k.padEdge);
            pad=new Pad.State{buttons=b,rightTrigger=(byte)(c.attack?255:0),lx=Stick(c.x),ly=Stick(c.z),
                rx=Stick(dx/(Dt*158)),ry=Stick(dy/(Dt*115))};
            game.Frame(new Keys{focus=true},Dt);
            if(b!=0){pad.buttons=0;game.Frame(new Keys{focus=true},Dt);}   // Let go.
        }else{
            k.focus=true;k.controls=c;k.dx=dx;k.dy=dy;game.Frame(k,Dt);
        }
        Verify(++frames<60*400,"finished in time");
        if(S==null || game.lesson==null)return;
        Verify(S.hp>0 && S.result>=0,"the bucket cannot be lost");
        Verify(S.time<49 && S.next==0,"the night's own waves stay away");
        string text=game.lesson.Text(S,usePad,game.settings);
        Verify(text.Length>0 && text.Length<150,"card text fits: "+text);
    }
    void Wait(float seconds){for(int i=0;i<seconds*60;i++)Do(default,false);}
    void See(){Look?.Invoke(game,shot++);}
    void Face(V target){
        for(int i=0;i<240;i++){
            V d=target-Me.Eye;
            Do(new Orders{yaw=d.Yaw,pitch=d.Pitch});
            if(V.Aim(game.yaw,game.pitch).Dot(d.Unit)>.9995f)return;
        }
        throw new Exception("could not face target");
    }
    void Walk(V target,bool dig=false,float near=.25f){
        for(int i=0;(target-Me.pos).Flat.Len>near;i++){
            V d=(target-Me.pos).Flat;
            bool ahead=V.Aim(game.yaw).Dot(d.Unit)>.98f;
            Do(new Orders{yaw=d.Yaw,z=ahead?1:0,attack=dig});
            Verify(i<1800,"stuck walking at "+game.lesson.at);
        }
    }
    void Shoot(){
        Pest t=null;foreach(var f in S.foes)if(t==null||f.z<t.z)t=f;
        if(t==null){Do(default,false);return;}
        V d=t.Target(S.g)-Me.Eye;
        Do(new Orders{yaw=d.Yaw,pitch=d.Pitch,attack=true});
    }
    void Reach(Lesson.Step step){
        for(int i=0;game.lesson.at!=step;i++){Verify(i<200,"did not reach "+step+" from "+game.lesson.at);Do(default,false);}
    }
    void Begin(){
        game.menu.Open(TitleMenu.Page.Main,game.menu.Items(game).FindIndex(r=>r.act==TitleMenu.Act.Learn));
        if(usePad){
            pad=new Pad.State{buttons=A};game.Frame(new Keys{focus=true},Dt);pad=default;game.Frame(new Keys{focus=true},Dt);
        }else game.Frame(new Keys{focus=true,confirm=true},Dt);
        Verify(game.lesson!=null && S!=null && game.solo && game.link.Address=="" && !game.Opening,"starts from the title without a port");
        frames=0;
    }
    void Skip()=>Do(default,false,usePad?new Keys{padEdge=Right}:new Keys{back=true});
    void Play(){
        if(usePad){pad.rightTrigger=255;game.Frame(new Keys{focus=true},Dt);pad=default;game.Frame(new Keys{focus=true},Dt);}   // Wake the pad.
        See();Begin();
        // Nothing happens however long she takes.
        Wait(60);Verify(game.lesson.at==Lesson.Step.Walk && S.foes.Count==0 && S.hp==Night.MaxHp,"waits on the first step");See();
        Walk(new V(-1,0,-1.5f));Walk(new V(-3.5f,0,-1.5f));
        Reach(Lesson.Step.Defend);
        Wait(9);Verify(S.foes.Count==2,"the first wave comes with its step");Face(S.foes[0].Target(S.g));See();
        // Even ignored, the wave cannot end the night.
        Wait(60);Verify(S.hp>=Night.MaxHp*.39f && S.foes.Count==2 && S.result==0,"ignored wave");
        while(S.foes.Count>0)Shoot();
        Wait(.5f);See();Reach(Lesson.Step.Sling);
        Wait(20);Verify(S.foes.Count==0,"waits for the sling");
        V sling=S.slings[0].pos;
        Walk(new V(sling.x*1.9f,0,1));Face(sling.Up(1.5f));See();
        Do(new Orders{use=true},false);Verify(S.Seat(0)!=null,"mounted");
        for(int i=0;i<60*35 && (i<240 || S.foes.Count>0);i++){Shoot();if(i==170)See();}
        // Leaving it pointed the wrong way is not enough.
        Face(Me.Eye+V.Aim(180));Do(new Orders{use=true,yaw=180});Wait(2);
        Verify(S.Seat(0)==null && game.lesson.at==Lesson.Step.Sling,"wrong way");
        Do(new Orders{use=true},false);Verify(S.Seat(0)!=null,"mounted again");
        Face(S.g.pads[S.g.first].Up(1.5f));See();Do(new Orders{use=true},false);
        Reach(Lesson.Step.Mine);Face(Grove.Dock.Up(1.4f));See();
        Walk(new V(sling.x*1.9f,0,-3));Walk(Grove.Dock+new V(0,0,2.5f));Wait(1);
        Do(new Orders{use=true},false);Verify(Me.riding,"riding down");Wait(1);See();
        while(Me.riding)Do(default,false);
        Wait(20);
        Walk(Grove.Cell(0,1));
        for(int gem=0;Me.bag<Lesson.Haul;gem++){
            Verify(gem<8,"enough gems for a bag");
            Rock r=Burrow.Nearest(S,Me.pos);Face(r.Pos.Up(1.5f));if(gem<2)See();
            foreach(V to in Burrow.Route(S,Me.pos,r.x,r.z))Walk(to,true);
        }
        foreach(V to in Burrow.Route(S,Me.pos,0,1))Walk(to,true);
        Verify(Me.bag==Lesson.Haul,"full bag "+Me.bag);
        Reach(Lesson.Step.Bank);See();
        Walk(Grove.Cell(0,1)+new V(0,0,-.9f));Walk(Grove.Dock,false,.4f);Verify(Me.bag==0 && S.freight==12,"loaded");Wait(.5f);See();
        Do(new Orders{use=true},false);while(Me.riding)Do(default,false);
        Verify(S.stone==12,"banked");Reach(Lesson.Step.Build);
        V post=S.g.pads[S.g.first+2];
        Walk(Grove.Dock+new V(0,0,3));Walk(new V(post.x>0?4.5f:-4.5f,0,-3));Face(post.Up(1.5f));See();Walk(post+new V(0,0,-1.6f));Face(post.Up(1.2f));See();
        Do(new Orders{build=true},false);Verify(S.gates[S.g.first+2]>0 && S.stone==8,"built");
        Reach(Lesson.Step.Research);See();
        Do(default,false,new Keys{techPage=true});Verify(game.researchPage,"board");See();
        if(usePad)Do(new Orders{use=true},false);else Do(default,false,new Keys{techBuy=true});
        Verify(S.HasTech(0) && S.stone==0,"bought");
        if(usePad)Do(new Orders{drop=true},false);else Do(default,false,new Keys{techPage=true});
        Verify(!game.help,"board closed");
        Reach(Lesson.Step.Knock);
        for(int i=0;S.result==0;i++){Shoot();if(i==60*8)See();}
        Verify(S.result==1 && S.kills==12,"finished "+S.kills);
        Verify(game.lesson!=null,"result stays up");
        Do(new Orders{use=usePad},false,new Keys{roll=true});Verify(game.lesson!=null && S.result==1,"a held button does not close the result");
        Wait(4);See();
        // Learn again, then leave through the title.
        Do(new Orders{upgrade=usePad},false,new Keys{back=true});
        Verify(game.lesson!=null && S.result==0 && game.lesson.at==Lesson.Step.Walk && S.stone==0 && S.tech==0,"replay");
        Wait(.2f);Do(default,false,new Keys{menu=true});Verify(game.pause,"options");See();
        if(usePad)Do(new Orders{drop=true},false);else Do(default,false,new Keys{menu=true});
        Verify(game.link==null && game.lesson==null && game.seed==4321,"title keeps its seed");
        // Every step can be skipped from wherever she stands.
        Begin();
        for(int i=0;S.result==0;i++){Verify(i<Lesson.Steps,"skips");Skip();Wait(.1f);}
        Verify(S.result==1 && S.heading!=180,"skipped to the end");
        Wait(2);Do(new Orders{use=usePad},false,new Keys{roll=!usePad});Left("play on");
        // Or the whole thing at once.
        Begin();Do(new Orders{z=1},false);Do(default,false,new Keys{roll=true});
        Verify(game.lesson!=null,"no skipping by accident");
        Do(default,false,new Keys{menu=true});Do(new Orders{upgrade=usePad},false,new Keys{roll=true});Left("skip tutorial");
    }
    void Left(string what){
        Verify(game.lesson==null && game.seed==4321 && S!=null && !S.held && S.g.seed==4321 && game.solo,what);
        game.Dispose();
    }
    public static void Run(string only=""){
        foreach(bool pad in new[]{false,true}){
            if(only==(pad?"key":"pad"))continue;
            var bot=new GuideChecks(pad);
            using(bot.game)bot.Play();
        }
        Console.WriteLine("PASS guided night by "+(only==""?"keyboard and pad":only)+", waiting, skipping and replay");
    }
}
