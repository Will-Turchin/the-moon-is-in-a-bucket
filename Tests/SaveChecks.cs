using System;
using System.IO;
using System.Reflection;
using Pond;

// Saves on disk: complete nights, continuing, best results and files that have gone bad.
static class SaveChecks
{
    const float Tick=1f/60;
    static void Verify(bool value,string message){if(!value)throw new Exception("Saves: "+message);}
    // Give every field a value no fresh night has. A field added later is covered without touching this.
    static void Fill(object o,ref int n){
        foreach(var f in o.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)){
            n++;
            if(f.FieldType==typeof(int)){if(f.Name!="round"&&f.Name!="result")f.SetValue(o,Small(f.Name)?1:n);}
            else if(f.FieldType==typeof(byte))f.SetValue(o,(byte)(n%200+1));
            else if(f.FieldType==typeof(bool))f.SetValue(o,!(bool)f.GetValue(o));
            else if(f.FieldType==typeof(float))f.SetValue(o,f.Name=="rise"?.5f:f.Name=="lift"||f.Name=="goal"||f.Name=="home"?-n%30-.5f:n+.25f);
            else if(f.FieldType==typeof(V))f.SetValue(o,new V(n,n+.5f,-n));
            else if(f.FieldType.IsArray||f.Name=="g"||f.Name=="foes"){}
            else throw new Exception("Saves: teach SaveChecks about "+f.DeclaringType.Name+"."+f.Name);
        }
    }
    static bool Small(string name)=>name=="carrier"||name=="mount"||name=="lane"||name=="kind"||name=="count";
    static void Same(object a,object b,string path){
        foreach(var f in a.GetType().GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)){
            object x=f.GetValue(a),y=f.GetValue(b);string at=path+"."+f.Name;
            if(f.Name=="g")Verify(((Grove)x).seed==((Grove)y).seed,at);
            else if(x is System.Collections.IList p){
                var q=(System.Collections.IList)y;Verify(p.Count==q.Count,at+" count");
                for(int i=0;i<p.Count;i++)
                    if(p[i].GetType().IsPrimitive)Verify(p[i].Equals(q[i]),at+"["+i+"]");else Same(p[i],q[i],at+"["+i+"]");
            }else Verify(x.Equals(y),at);
        }
    }
    static Night Full(){
        var s=new Night(205,7);int n=0;
        for(int i=0;i<3;i++)s.foes.Add(new Pest());
        Fill(s,ref n);
        s.held=false;                          // Only the guided night sets it, and that is never saved.
        s.freed=0;                             // A tally for ClipChecks. Not saved either.
        foreach(var list in new object[][]{s.slings,s.players,s.foes.ToArray()})foreach(var o in list)Fill(o,ref n);
        for(int i=0;i<4;i++)s.gates[i]=11.5f*(i+1);
        for(int i=0;i<s.pile.Length;i++)s.pile[i]=i+5;
        for(int i=0;i<s.touch.Length;i++)s.touch[i]=(byte)(i+3);
        for(int i=0;i<s.rock.Length;i++)s.rock[i]=i%(s.g.rocks[i].hits+1);
        return s;
    }
    static void Forge(string path,byte version){
        byte[] bytes=File.ReadAllBytes(path);bytes[5]=version;
        uint c=~0u;
        for(int i=0;i<bytes.Length-4;i++){c^=bytes[i];for(int k=0;k<8;k++)c=(c>>1)^((c&1)!=0?0xedb88320u:0);}
        BitConverter.GetBytes(~c).CopyTo(bytes,bytes.Length-4);File.WriteAllBytes(path,bytes);
    }
    static void Files(string folder){
        var store=new Saves(folder);string run=Path.Combine(folder,"night.sav"),profile=Path.Combine(folder,"profile.sav");
        Verify(!store.hasRun && store.found==0 && store.trouble=="" && !Directory.Exists(folder),"first launch");
        var full=Full();
        Verify(store.SaveRun(new Run{night=full,shared=true,lessons=5}),"write");
        var back=new Saves(folder).LoadRun();
        Verify(back!=null && back.shared && back.lessons==5,"read back");Same(full,back.night,"night");

        // A continued night plays out exactly as the uninterrupted one would.
        var a=new Night(206);var fire=new Orders{attack=true,yaw=20,pitch=-3};
        for(int i=0;i<60*75;i++)a.Tick(fire,default,Tick);
        Verify(a.result==0 && a.foes.Count>0,"busy night");
        store.SaveRun(new Run{night=a});var b=store.LoadRun().night;
        for(int i=0;i<60*60;i++){a.Tick(fire,default,Tick);b.Tick(fire,default,Tick);}
        Same(a,b,"continued");

        // A night saved in the old open tunnels goes on in a fresh mine, with nobody left inside the stone.
        var dug=new Night(205){time=60,stone=9};dug.rock[3]=0;dug.players[0].pos=Grove.Cell(0,4);dug.turnip=Grove.Cell(3,3);
        store.SaveRun(new Run{night=dug});Forge(run,2);
        var moved=store.LoadRun().night;
        Verify(moved.stone==9 && moved.rock[3]==moved.g.rocks[3].hits && moved.Clear(moved.players[0].pos) && moved.turnip.Equals(moved.g.bulb),"older mine");

        // Flip every byte, then cut the file at every length. Nothing may load or throw.
        store.SaveRun(new Run{night=new Night(1)});store.SaveRun(new Run{night=new Night(2)});
        byte[] good=File.ReadAllBytes(run);
        void Break(byte[] bytes,string what){
            File.Delete(run+".bak");File.WriteAllBytes(run,bytes);
            Verify(store.LoadRun()==null && store.trouble!="" && !store.hasRun,what);
        }
        for(int i=0;i<good.Length;i+=i<40?1:7){var bad=(byte[])good.Clone();bad[i]^=0x41;Break(bad,"flipped byte "+i);}
        for(int i=0;i<good.Length;i+=i<40?1:37){var bad=new byte[i];Array.Copy(good,bad,i);Break(bad,"cut at "+i);}
        Break(new byte[2<<20],"oversized");
        Verify(File.Exists(run+".bad"),"damaged file set aside");
        // The previous copy stands in for a damaged one.
        store.SaveRun(new Run{night=new Night(1)});store.SaveRun(new Run{night=new Night(2)});
        File.WriteAllText(run,"scribble");
        Verify(new Saves(folder).LoadRun()?.night.g.seed==1,"backup night");
        // Impossible values with a valid checksum.
        foreach(Action<Night> spoil in new Action<Night>[]{n=>n.time=float.NaN,n=>n.hp=0,n=>n.result=-1,n=>n.carrier=9,
            n=>n.rock[0]=99,n=>n.foes.Add(new Pest{kind=50}),n=>n.players[0].pos.x=float.PositiveInfinity,n=>n.next=9999}){
            var n=new Night(3);spoil(n);store.ClearRun();store.SaveRun(new Run{night=n});
            Verify(store.LoadRun()==null,"impossible night");
        }

        // Best results: a win beats a loss, then health, then spirits. Modes are separate.
        Night End(int result,float time,float hp,int kills)=>new Night(9){result=result,time=time,hp=hp,kills=kills};
        Verify(store.Finish(new Best(End(-1,200,0,50)),false) && !store.Finish(new Best(End(-1,150,0,90)),false),"longest loss");
        Verify(store.Finish(new Best(End(1,322,40,80)),false) && !store.Finish(new Best(End(-1,400,0,99)),false),"win beats loss");
        Verify(store.Finish(new Best(End(1,322,90,70)),false) && !store.best[1].any,"healthier win");
        // Two windows writing in turn keep each other's finds.
        var other=new Saves(folder);store.AddPages(3);other.AddPages(8);other.Finish(new Best(End(1,330,120,60)),true);
        var again=new Saves(folder);
        Verify(again.found==11 && again.best[0].hp==90 && again.best[1].hp==120,"merged profile");
        File.WriteAllText(profile,"scribble");
        Verify((new Saves(folder).found&3)==3,"backup profile");
        File.Delete(profile);File.Delete(profile+".bak");File.WriteAllText(profile,"scribble");
        var fresh=new Saves(folder);Verify(fresh.found==0 && fresh.trouble!="","damaged profile");
        fresh.AddPages(4);Verify(new Saves(folder).found==4,"profile works again");

        // Files from a newer game stay exactly as they are.
        store.SaveRun(new Run{night=new Night(4)});
        foreach(string path in new[]{run,profile}){
            Forge(path,99);
        }
        byte[] newRun=File.ReadAllBytes(run),newProfile=File.ReadAllBytes(profile);
        var old=new Saves(folder);
        Verify(!old.hasRun && old.trouble.Contains("newer"),"newer version noticed");
        Verify(!old.SaveRun(new Run{night=new Night(5)}),"newer night kept");old.ClearRun();old.AddPages(1);
        Verify(Convert.ToBase64String(File.ReadAllBytes(run))==Convert.ToBase64String(newRun) &&
            Convert.ToBase64String(File.ReadAllBytes(profile))==Convert.ToBase64String(newProfile),"newer files untouched");

        // A folder that cannot be made is reported, not thrown.
        string blocked=Path.Combine(folder,"file");File.WriteAllText(blocked,"");
        var stuck=new Saves(Path.Combine(blocked,"sub"));stuck.AddPages(1);
        Verify(!stuck.SaveRun(new Run{night=new Night(6)}) && stuck.trouble!="" && stuck.found==1,"unwritable folder");
    }
    static void Session(string folder){
        void Frames(Play p,int n,Keys k=default){for(int i=0;i<n;i++){k.focus=true;p.Frame(k,Tick);k.menu=k.accept=k.confirm=k.click=false;}}
        int foes;float time;
        using(var game=new Play{seed=205,cinematics=true}){
            game.Remember(new Saves(folder));Verify(!game.CanContinue,"nothing to continue");
            game.Continue();Verify(game.link==null && game.menu.Items(game)[0].act==TitleMenu.Act.Solo,"continue without a save");
            game.Start(false,Pair.TestPort);Frames(game,1);game.opening=-1;
            Frames(game,60*5);Frames(game,1,new Keys{menu=true});Frames(game,1,new Keys{menu=true});Frames(game,1,new Keys{accept=true});
            Verify(game.s==null && !game.CanContinue,"a stray start is not kept");
            game.Start(false,Pair.TestPort);Frames(game,1);game.opening=-1;
            game.s.time=60;game.s.Join();game.s.stone=33;game.s.tech=1<<8;game.found=5;game.yaw=70;game.pitch=-9;
            game.s.players[0].pos=new V(-6,0,2);
            Frames(game,60*8);foes=game.s.foes.Count;time=game.s.time;
            // Closing the window goes through Dispose.
        }
        using(var game=new Play{cinematics=true}){
            game.Remember(new Saves(folder));
            Verify(game.CanContinue && game.found==5,"offered after a restart");
            Verify(game.menu.Items(game)[0].act==TitleMenu.Act.Continue,"first row of the title");
            Frames(game,1,new Keys{confirm=true});
            Verify(game.solo && game.pause,"continued alone and paused");
            Verify(game.s!=null && game.s.g.seed==205 && game.s.time==time && game.s.stone==33 && game.s.HasTech(8),"same night");
            Verify(game.s.count==1 && game.s.foes.Count<=foes && !game.Opening,"alone, without the film");
            Verify(Math.Abs(game.yaw-70)<.01f && Math.Abs(game.pitch+9)<.01f,"facing the same way");
            Frames(game,1,new Keys{click=true});Frames(game,5);Verify(game.s.time>time && !game.Opening && Math.Abs(game.yaw-70)<.01f,"plays on");
            // Autosave protects against a crash, with no clean exit.
            float before=new Saves(folder).runTime;Frames(game,60*11);
            Verify(new Saves(folder).runTime>before+9,"autosave");
            // Leaving keeps the night, and hosting it lets a partner join again.
            Frames(game,1,new Keys{menu=true});Frames(game,1,new Keys{menu=true});
            Verify(game.Keeps,"leaving keeps it");
            Frames(game,1,new Keys{accept=true});
            Verify(game.s==null && game.CanContinue,"back at the title");
            game.menu.Open(TitleMenu.Page.Multiplayer);
            Verify(game.menu.Items(game).Exists(r=>r.act==TitleMenu.Act.HostSaved),"host saved night row");
            game.Continue(()=>new TcpGate(Pair.TestPort,false));
            Verify(game.s!=null && !game.solo && game.s.g.seed==205,"hosted again");
            Frames(game,1);Verify(game.leaving==Play.Exit.None,"no stale question");
            Frames(game,1,new Keys{click=true});
            using(var guest=new Play()){
                guest.Remember(new Saves(folder));guest.Start(true,Pair.TestPort);
                for(int i=0;i<200 && guest.s==null;i++){Frames(game,1);System.Threading.Thread.Sleep(1);Frames(guest,1);}
                Verify(guest.s!=null && game.s.count==2 && guest.s.stone==game.s.stone,"partner rejoins");
            }
            Frames(game,3);
            game.s.time=400;game.s.next=game.s.g.knocks.Count;game.s.foes.Clear();Frames(game,3);
            Verify(game.s.result==1 && game.newBest && !game.CanContinue,"finished night leaves the slot");
        }
        var end=new Saves(folder);
        Verify(!end.hasRun && end.best[1].won && !end.best[0].any,"win recorded as a pair");
    }
    public static void Run(){
        string root=Path.Combine(Path.GetTempPath(),"MoonBucketSaves"+System.Diagnostics.Process.GetCurrentProcess().Id);
        try{Files(Path.Combine(root,"files"));Session(Path.Combine(root,"session"));}
        finally{if(Directory.Exists(root))Directory.Delete(root,true);}
        Console.WriteLine("PASS saves: every field, exact continuation, damage, backups, newer versions, best nights, title flow");
    }
}
