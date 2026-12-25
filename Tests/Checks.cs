using System;
using Pond;

static class Checks
{
    static void Verify(bool ok,string what){if(!ok)throw new Exception(what);}
    static void Step(Night s,int n){
        for(int i=0;i<n;i++)s.Tick(default,default,1f/60);
    }
    static void Combat(){
        Night s=new Night(205);
        int lane=s.g.root;
        Pest Make(int kind,float z){
            var f=new Pest{lane=lane,kind=kind,z=z,hp=500};
            s.foes.Add(f);return f;
        }
        s.sentryCool=999;
        s.gates[lane]=100;s.gates[lane+2]=100;
        Pest runner=Make(0,16), cap=Make(1,16);
        Step(s,120);
        Verify(runner.z>=15 && cap.z<15 && s.gates[lane]<100,"climber did not bypass wicker");
        s.foes.Clear();s.gates[lane]=100;
        var stump=Make(2,17);
        Step(s,180);
        Verify(s.gates[lane]==0 && stump.z<15.9 && s.gates[lane+2]==100 && s.hp==100,"first break");
        Step(s,360);
        Verify(s.gates[lane+2]<100 && s.hp==100,"fallback");
        s.foes.Clear();
        Make(0,.85f);s.ward=2;Step(s,60);Verify(s.hp==100,"ward leak");
        Step(s,90);Verify(s.hp<100,"ward stuck");
        s.foes.Clear();s.heading=0;
        var side=Make(1,11);
        Verify(!s.InArc(side),"narrow arc");s.wide=true;Verify(s.InArc(side),"wide arc");
        s.players[0].pos=Grove.Cell(0,1);
        var ray=side.Target(s.g)-s.players[0].Eye;
        s.Tick(new Orders{attack=true,yaw=ray.Yaw,pitch=ray.Pitch},default,1f/60);
        Verify(side.hp==500,"wand through mine ceiling");
        Console.WriteLine("PASS outer bypass, runner delay, stump breach, fallback, temporary ward, wider coverage, mine isolation");
    }
    static void Session(){
        const float dt=1f/60;
        Keys focus=new Keys{focus=true};
        using(var h=new Play())
        using(var j=new Play()){
            h.seed=205;h.Start(false);
            Verify(h.s!=null,"host failed");
            for(int i=0;i<13000 && h.s.result==0;i++)h.Frame(focus,dt);
            Verify(h.s.result==-1 && h.s.hp==0 && h.s.count==1,"host-only loss");
            h.Frame(new Keys{focus=true,replay=true},dt);
            Verify(h.s.g.seed==205 && h.s.hp==100 && h.s.result==0,"replay");
            j.Start(true);
            void Exchange(){
                for(int i=0;i<10;i++){
                    h.Frame(focus,dt);j.Frame(focus,dt);System.Threading.Thread.Sleep(1);
                }
            }
            Exchange();
            Verify(h.s.count==2 && j.s.g.seed==205,"late join");
            h.Frame(new Keys{focus=true,roll=true},dt);Exchange();
            Verify(j.s.round==3 && j.s.g.seed==h.s.g.seed && j.s.g.seed!=205,"new seed propagation");
            h.Frame(new Keys{focus=true,replay=true},dt);Exchange();
            Verify(j.s.round==4 && j.s.time<.5f,"paired restart");
            j.Dispose();
            for(int i=0;i<60 && h.s.count!=1;i++){h.Frame(focus,dt);System.Threading.Thread.Sleep(1);}
            Verify(h.s.count==1,"disconnect");
            Console.WriteLine("PASS host-only loss, replay, late join, seed change, paired restart, disconnect");
        }
    }

    // A controlled pressure comparison. Same aim and fire interval in both knocks.
    static void Pressure(int seed){
        var s=new Night(seed);
        s.players[0].pos=s.g.sling.Up(.72f);s.mount=0;
        s.gates[s.g.first]=100;
        float afterFirst=0;
        for(int i=0;i<60*340 && s.result==0;i++){
            Pest closest=null;
            foreach(var f in s.foes)
                if(closest==null || f.z<closest.z)closest=f;
            Orders controls=default;
            if(closest!=null){
                V delta=closest.Target(s.g)-s.players[0].Eye;
                controls.yaw=delta.Yaw;controls.pitch=delta.Pitch;
                controls.attack=i%47==0;
            }
            s.Tick(controls,default,1f/60);
            if(i==177*60)afterFirst=s.hp;
        }
        Console.WriteLine("Single manual defender, one gate, a shot per 47 ticks, seed {0}: first {1:F1} HP, end {2:F1} HP",seed,afterFirst,s.hp);
        Verify(afterFirst>0 && s.hp<afterFirst,"no pressure increase");
    }
    public static void Run(){
        foreach(Func<float,float> curve in new Func<float,float>[]{Motion.Cast,Motion.Mine,Motion.Strike}){
            float previous=0,peak=0;
            for(int i=0;i<=300;i++){
                float value=curve(i/300f);
                Verify(value>=-.33f && value<=1.001f && Math.Abs(value-previous)<.047f,"animation continuity");
                peak=Math.Max(peak,value);previous=value;
            }
            Verify(curve(0)==0 && curve(1)==0 && peak>.99f,"animation contact or seam");
        }
        for(int i=0;i<=360;i++){
            var pose=Pose.At(new V(),i,i%160-80).Roll(i).Tilt(35);
            Verify(Math.Abs(pose.x.Dot(pose.y))<.0001 && Math.Abs(pose.z.Len-1)<.0001,"joint basis");
            var handle=Pose.At(Grove.Winch.Up(1.22f)).Tilt(i).Point(.998f,.48f,0);
            Verify(Math.Abs((handle-Grove.Winch.Up(1.22f)-new V(.998f,0,0)).Len-.48f)<.0001,"winch orbit");
        }
        Console.WriteLine("PASS action curves, joint transforms and crank orbit");
        var pad=new Pad();
        var sample=new Pad.State{buttons=0xf100,rightTrigger=110,leftTrigger=100,ly=32767,rx=-32768};
        var key=pad.Map(sample,1f/60);var c=key.controls;
        Verify(c.attack && c.dig && c.use && c.build && c.upgrade && c.drop && c.crank && c.z>.99 && key.dx<0,"pad buttons");
        c=pad.Map(sample,1f/60).controls;
        Verify(!c.use && !c.build && !c.upgrade && !c.drop && c.crank,"pad edges");
        Console.WriteLine("PASS synthetic XInput mapping");
        Combat();Session();Pressure(205);Pressure(206);
    }
}
