using System;
using System.IO;
using Pond;

// The Settings screen driven through Play.Frame, as mouse, keyboard and gamepad, and the file it writes.
static class SettingsChecks
{
    static void Verify(bool ok,string why){if(!ok)throw new Exception("settings: "+why);}
    static void Files(){
        string dir=Path.Combine(Path.GetTempPath(),"MoonBucketSettings"+System.Diagnostics.Process.GetCurrentProcess().Id),path=Path.Combine(dir,"new","settings.ini");
        try{
            var s=Settings.Load(path);
            s.Save();Verify(!File.Exists(path),"an unchanged file was written");
            s.fullscreen=s.invertY=true;s.master=65;s.music=0;s.effects=5;s.sensitivity=245;s.soundOff=true;s.dirty=true;
            s.Bind(Act.Jump,342);s.Bind(Act.Cast,2);s.Bind(Act.Crank,'=');s.Bind(Act.Map,';');s.Save();
            Verify(File.Exists(path) && !s.failed && Directory.GetFiles(Path.GetDirectoryName(path)).Length==1,"save leaves one file");
            s.master=60;s.dirty=true;s.Save();Verify(!s.failed,"save over an existing file");
            var t=Settings.Load(path);
            Verify(t.fullscreen && t.invertY && t.master==60 && t.music==0 && t.effects==5 && t.sensitivity==245 && !t.soundOff,"values round trip");
            for(int i=0;i<s.keys.Length;i++)Verify(t.keys[i]==s.keys[i],"keys round trip");
            File.WriteAllText(path,"nonsense\nmaster_volume=9999\nmusic_volume=loud\nmouse_sensitivity=-4\nkey.Jump=Banana\nkey.Seed=H\nkey.Use=X\nkey.9=Z\n=\n");
            t=Settings.Load(path);
            Verify(t.master==100 && t.music==100 && t.sensitivity==Settings.Slowest && t.Name(Act.Jump)=="Space" && t.Name(Act.Seed)=="N" && t.Name(Act.Use)=="X","bad lines are ignored");
            File.WriteAllText(path,"key.Use=X\nkey.Drop=X\n");
            Verify(Settings.Load(path).Name(Act.Use)=="E","shared keys fall back to the defaults");
            // A file where the folder should be cannot be saved into, and must not throw.
            string blocked=Path.Combine(path,"settings.ini");
            t=Settings.Load(blocked);t.dirty=true;t.Save();Verify(t.failed,"a failed save is reported");
        }finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
    static void Binding(){
        var s=new Settings();
        Verify(s.Bind(Act.Jump,'E')!="" && s.Name(Act.Jump)=="E" && s.Name(Act.Use)=="Space","swap");
        Verify(s.Bind(Act.Jump,256)!="" && s.Name(Act.Jump)=="E","Esc stays free");
        Verify(s.Bind(Act.Sound,'H')!="" && s.Name(Act.Sound)=="M","title keys stay free");
        s.Bind(Act.Crank,'H');
        Verify(s.Bind(Act.Crank,'M')!="" && s.Name(Act.Sound)=="M" && s.Name(Act.Crank)=="H","a swap cannot take a title key either");
        var k=new Keys();int down='E';
        s.Read(ref k,c=>c==down,c=>c==down);Verify(k.controls.jump && !k.controls.use,"rebound key acts");
        down=32;s.Read(ref k,c=>c==down,c=>c==down);Verify(!k.controls.jump && k.controls.use,"swapped key acts");
        s.Reset();
        foreach(int code in Settings.Codes){s.Bind(Act.Jump,code);Verify(new System.Collections.Generic.HashSet<int>(s.keys).Count==s.keys.Length,"no shared keys");}
    }
    static void Screen(){
        ushort buttons=0;
        uint ReadPad(uint i,out Pad.State state){state=new Pad.State{buttons=buttons};return i==0?0u:1167u;}
        using(var app=new Play{pad=new Pad(ReadPad),seed=20}){
            var o=app.options;var s=app.settings;
            void Frame(Keys k){k.focus=true;app.Frame(k,1f/60);}
            void Type(int code)=>Frame(new Keys{pressed=code,menu=code==256,techMove=code==262?6:code==263?-6:code==264?1:code==265?-1:0,mouseX=5,mouseY=5});
            void Click(Options.Box b,float x=-1)=>Frame(new Keys{click=true,drag=true,pressed=1,mouseX=x<0?b.x+20:x,mouseY=b.y+b.h/2});
            Frame(new Keys{mouseX=5,mouseY=5});
            o.Open();
            // Keys that act on the title are swallowed.
            Frame(new Keys{digit=3,roll=true});Verify(app.link==null && app.seed==20,"title input is blocked");
            Type(257);Verify(s.fullscreen,"Enter toggles");
            Type(264);Type(263);Type(263);Verify(s.master==90,"arrows lower the volume");
            for(int i=0;i<60;i++)Frame(new Keys{heldMove=-6,mouseX=5,mouseY=5});Verify(s.master<70 && s.master>0,"holding repeats");
            Type(265);Type(265);Verify(o.row==Options.Count-1,"rows wrap");
            Type(258);Verify(o.row<Options.FirstKey,"Tab changes column");
            Type(256);Verify(!o.open && app.link==null,"Esc closes only the screen");
            o.Open();
            Click(Options.Row(Options.Music),Options.TrackX+Options.TrackW/2);Verify(s.music==50,"click a slider");
            Frame(new Keys{drag=true,mouseX=2000,mouseY=5});Verify(s.music==100 && o.row==Options.Music,"drag past the end");
            s.musicOff=true;Click(Options.Row(Options.Music),Options.TrackX);Verify(s.music==0 && !s.musicOff,"a slider unmutes");
            Frame(new Keys());Click(Options.Row(Options.Invert));Verify(s.invertY,"click a toggle");
            Click(Options.Row(Options.FirstKey+(int)Act.Jump));Verify(o.waiting==(int)Act.Jump,"click a key");
            Frame(new Keys{pressed='M',sound=true,controller=true});
            Verify(s.Name(Act.Jump)=="M" && s.Name(Act.Sound)=="Space" && !app.toggleSound && o.waiting<0,"rebinding does not trigger the old action");
            Click(Options.Row(Options.FirstKey+(int)Act.Cast));Frame(new Keys{pressed=2});Verify(s.Name(Act.Cast)=="Right click","mouse buttons bind");
            Click(Options.Row(Options.FirstKey));Type(256);Verify(o.open && o.waiting<0 && s.Name(Act.Forward)=="W","Esc cancels a rebind");
            Click(Options.Row(Options.Reset));Verify(s.invertY && o.sure,"reset asks first");
            Click(Options.Row(Options.Reset));Verify(!s.invertY && s.Name(Act.Jump)=="Space" && !s.fullscreen,"reset");
            Click(Options.Row(Options.Close));Verify(!o.open,"Back closes");

            app.Start(false,Pair.TestPort);
            Frame(new Keys());
            Type('O');Verify(!o.open,"O does nothing in play");
            s.sensitivity=200;s.invertY=true;Frame(new Keys{dx=3,dy=2});Verify(app.yaw==6 && app.pitch==-4,"look scale and invert");
            s.sensitivity=100;s.invertY=false;
            Type(256);Verify(app.pause,"pause");
            Click(Options.Pause);Verify(o.open && app.pause,"click opens from pause");
            Click(Options.Row(Options.Close));Verify(!o.open && app.pause && !app.CaptureMouse,"closing returns to pause");
            Type('O');Type(256);Verify(!o.open && app.pause && app.link!=null,"Esc returns to pause");

            // The same on a gamepad. Only the new key itself needs the keyboard.
            void Press(ushort b){buttons=0;Frame(new Keys());buttons=b;Frame(new Keys());}
            Press(16);Verify(app.pad.active && o.open,"Start opens from pause");
            Press(2);Press(4);Verify(o.row==Options.Master && s.master==95,"D-pad moves and adjusts");
            Press(512);Verify(o.row>=Options.FirstKey,"RB changes column");
            int bind=o.row-Options.FirstKey;Press(4096);Verify(o.waiting==bind,"A starts a rebind");
            buttons=0;Frame(new Keys{pressed='G'});Verify(s.keys[bind]=='G' && app.pad.active,"keyboard gives the key while the pad stays on");
            Press(4096);Press(8192);Verify(o.open && o.waiting<0,"B cancels a rebind");
            Press(8192);Verify(!o.open && app.pause && app.link!=null,"B returns to pause");
            Press(4096);Verify(!app.pause,"A resumes");
            s.invertY=true;s.sensitivity=300;
            Press(2);Press(8192);Press(4096);Verify(app.link==null,"B then A leaves to the title");
            o.Open();
            Press(8192);Verify(!o.open && app.seed==20,"B does not erase the seed");
        }
    }
    public static void Run(){
        Files();Binding();Screen();
        Console.WriteLine("PASS settings file, rebinding, mouse, keyboard and gamepad");
    }
}
