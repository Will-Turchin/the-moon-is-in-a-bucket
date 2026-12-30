using System;
using System.Collections.Generic;
using Pond;

// The witches' house: collision, reach, shared use, held time, and reading through a real session.
static class HouseChecks
{
    static void Verify(bool ok,string what){if(!ok)throw new Exception("house: "+what);}
    const float Tick=1f/60;
    static V In(float x,float y,float z)=>House.At+new V(x,y,z);

    // Every place a witch can stand, stepping from a start the way Night moves her.
    public static List<V> Roam(Night s,V start){
        const float step=.15f;
        var seen=new HashSet<(int,int,int)>();var open=new Queue<V>();var found=new List<V>();
        void Visit(V p){
            V q=p-House.At;
            if(q.x< -6||q.x>6||q.z< -6||q.z>8||!s.Clear(p))return;
            p.y=House.Ground(p);
            if(seen.Add(((int)Math.Round(q.x/step),(int)Math.Round(q.z/step),p.y>2?1:0))){open.Enqueue(p);found.Add(p);}
        }
        Visit(start);
        while(open.Count>0){
            V p=open.Dequeue();
            Visit(p+new V(step,0,0));Visit(p-new V(step,0,0));Visit(p+new V(0,0,step));Visit(p-new V(0,0,step));
        }
        return found;
    }
    static HashSet<int> Reached(Night s,List<V> places){
        var hit=new HashSet<int>();
        foreach(V p in places)for(int k=0;k<House.Things.Length+House.Notes.Length;k++){
            bool page=k>=House.Things.Length;int id=page?House.Pages+k-House.Things.Length:k;
            if(hit.Contains(id))continue;
            V eye=p.Up(1.52f),d=House.At+(page?House.Notes[k-House.Things.Length].p:House.Things[k].p)-eye;
            if(Math.Abs(d.Pitch)<80 && House.Target(s,eye,d.Unit)==id)hit.Add(id);
        }
        return hit;
    }
    static void Plan(int seed){
        var s=new Night(seed);V porch=In(0,0,7.3f);
        var shut=Roam(s,porch);
        Verify(shut.Count>50 && !shut.Exists(House.Inside),"closed door keeps everyone out");
        var from=Reached(s,shut);Verify(from.Count==1 && from.Contains(House.Door),"only the door from outside");
        s.touch[House.Door]++;
        var open=Roam(s,porch);
        Verify(open.Exists(p=>p.y==House.Loft),"stairs reach the loft");
        Verify(open.Exists(p=>p.y>1.5f && p.y<2.5f),"stairs climb gradually");
        bool Hidden(V p)=>House.Inside(p) && p.x-House.At.x>1.4f && p.z-House.At.z< -3.6f && p.y<2;
        Verify(!open.Exists(Hidden),"hidden room starts shut");
        var seen=Reached(s,open);
        for(int k=0;k<House.Fixtures;k++)Verify(seen.Contains(k),"cannot reach "+House.Verb(s,k));
        for(int k=0;k<House.Notes.Length;k++)Verify(seen.Contains(House.Pages+k)==(House.Notes[k].needs<0),"page "+k+" before opening things");
        s.touch[House.Shelf]++;s.touch[House.Trunk]++;
        open=Roam(s,porch);Verify(open.Exists(Hidden),"hidden room opens");
        seen=Reached(s,open);Verify(seen.Count==House.Fixtures+House.Notes.Length,"everything in reach once open");
        // Wherever she got to, she can get back out.
        foreach(V p in new[]{open.Find(Hidden),open.Find(q=>q.y==House.Loft)})
            Verify(Roam(s,p).Exists(q=>q.z-House.At.z>7),"way back to the porch");
    }
    static void Walk(Night s,float x,float z,int limit=400){
        V to=In(x,0,z);var p=s.players[0];
        for(int i=0;i<limit && (to-p.pos).Flat.Len>.1f;i++)s.Tick(new Orders{yaw=(to-p.pos).Flat.Yaw,z=1},default,Tick);
        Verify((to-p.pos).Flat.Len<=.1f,"stuck at "+(p.pos-House.At).x+","+(p.pos-House.At).y+","+(p.pos-House.At).z+" going to "+x+","+z);
    }
    static void Use(Night s,int k){
        V d=(House.At+House.Things[k].p-s.players[0].Eye).Unit;
        Verify(House.Target(s,s.players[0].Eye,d)==k,"aim at "+k);
        s.Tick(new Orders{yaw=d.Yaw,pitch=d.Pitch,use=true},default,Tick);
    }
    static void Visit(){
        var s=new Night(205);var p=s.players[0];p.pos=In(0,0,8.5f);
        Walk(s,0,6.2f);Verify(p.pos.y>.2f,"porch steps");
        float out0=s.time;Use(s,House.Door);Verify(s.On(House.Door) && s.time>out0,"door opens, night runs outside");
        Walk(s,0,4.75f);Use(s,House.Door);Verify(s.On(House.Door),"door never shuts on a witch");
        Walk(s,.6f,3.2f);Verify(p.pos.y==House.Floor && s.Hushed,"indoors");
        // Nothing in the night moves while everyone is home.
        s.foes.Add(new Pest{id=7,z=6,hp=36});s.ward=9;s.cranking=true;
        float held=s.time,hp=s.hp;int kills=s.kills;
        V aim=s.foes[0].Target(s.g)-p.Eye;
        for(int i=0;i<900;i++)s.Tick(new Orders{yaw=aim.Yaw,pitch=aim.Pitch,attack=true},default,Tick);
        Verify(s.time==held && s.hp==hp && s.ward==9 && s.foes[0].z==6 && s.foes[0].hp==36 && s.kills==kills && !s.cranking,"night waits");
        Walk(s,1,3.3f);Walk(s,2.2f,3.3f);Walk(s,2.2f,1.3f);
        Verify(p.pos.y>1.6f && p.pos.y<2.3f,"half way up "+p.pos.y);
        s.Tick(new Orders{jump=true},default,Tick);for(int i=0;i<90;i++)s.Tick(default,default,Tick);
        Verify(p.grounded && p.pos.y>1.6f && p.pos.y<2.3f,"jump on the stairs");
        Walk(s,2.2f,-1.2f);Verify(p.pos.y==House.Loft,"loft");
        Walk(s,.9f,-1.2f);
        // She cannot go over the rail, even with a run-up and a jump.
        for(int i=0;i<200;i++)s.Tick(new Orders{yaw=0,z=1,jump=i%20==0},default,Tick);
        Verify(p.pos.y>=House.Loft && p.pos.z-House.At.z<House.Edge,"loft rail");
        Walk(s,2.2f,-1.2f);Walk(s,2.2f,3.4f);Walk(s,.6f,3.4f);Verify(p.pos.y==House.Floor && p.grounded,"down again");
        for(int k=0;k<5;k++){int was=s.touch[House.Door];Walk(s,.3f,3.0f);Use(s,House.Door);Verify(s.touch[House.Door]==was+1,"door toggles");}
        Verify(!s.On(House.Door),"door shut from inside");
        for(int i=0;i<200;i++)s.Tick(new Orders{yaw=0,z=1},default,Tick);
        Verify(House.Inside(p.pos),"shut door holds");
        Use(s,House.Door);Walk(s,0,6.5f);Verify(!s.Hushed,"outside again");
        s.Tick(default,default,Tick);Verify(s.time>held && s.foes[0].z<6,"night resumes");
        // One witch out in it keeps the night going.
        s.Join();s.players[1].pos=In(0,House.Floor,2);float t=s.time;
        s.Tick(default,default,Tick);Verify(s.time>t,"partner outside");
        p.pos=In(.6f,House.Floor,3.2f);t=s.time;s.Tick(default,default,Tick);Verify(s.time==t && s.Hushed,"both home");
    }
    static void Session(){
        using(var host=new Play{seed=205})using(var guest=new Play()){
            host.Start(false,Pair.TestPort);guest.Start(true,Pair.TestPort);
            void Frames(int n,Keys a=default,Keys b=default){
                for(int i=0;i<n;i++){
                    a.focus=b.focus=true;host.Frame(a,Tick);System.Threading.Thread.Sleep(1);guest.Frame(b,Tick);
                    a.controls.use=b.controls.use=false;a.menu=b.menu=false;a.techMove=b.techMove=0;
                }
            }
            for(int i=0;i<200 && guest.s==null;i++)Frames(1);
            Verify(guest.s!=null && host.s.count==2,"paired");
            host.s.players[0].pos=In(-1.2f,House.Floor,3.4f);host.s.players[1].pos=In(2.0f,House.Floor,-2.2f);Frames(8);
            void Look(Play who,V at){
                V d=at-who.s.players[who.me].Eye;var k=new Keys{dx=d.Yaw-who.yaw,dy=d.Pitch-who.pitch};
                Frames(4,who==host?k:default,who==guest?k:default);
                // Frames repeats its keys, so settle the aim exactly.
                who.yaw=d.Yaw;who.pitch=d.Pitch;Frames(3);
            }
            void Press(Play who){var k=new Keys{controls=new Orders{use=true}};Frames(1,who==host?k:default,who==guest?k:default);Frames(10);}
            Look(guest,House.At+House.Things[House.Shelf].p);Press(guest);
            Verify(host.s.On(House.Shelf) && guest.s.On(House.Shelf),"guest opens the bookcase for both");
            float held=host.s.time;
            Look(host,House.At+House.Notes[0].p);Press(host);
            Verify(host.page==0 && host.found==1 && guest.page<0 && guest.found==0,"reading is private");
            V stood=host.s.players[0].pos;
            Frames(20,new Keys{dx=3,controls=new Orders{z=1,attack=true}});
            Verify(host.page==0 && (host.s.players[0].pos-stood).Len<.001f && host.s.time==held,"page holds her still");
            host.found|=1<<5;Frames(1,new Keys{techMove=6});Verify(host.page==5,"turn to the next found page");
            Frames(1,new Keys{techMove=6});Verify(host.page==0,"pages wrap");
            Frames(1,new Keys{menu=true});Verify(host.page<0 && !host.pause && host.s!=null,"Esc closes the page, not the game");
            host.s.players[0].pos=In(1.2f,House.Loft,-1.6f);Frames(4);
            Look(host,House.At+House.Things[House.Telescope].p);Press(host);
            Verify(host.scope && (host.eye-Play.ScopeEye).Len<.001f,"telescope");
            Frames(2,new Keys{controls=new Orders{z=1}});Verify(!host.scope,"walking leaves the telescope");
            host.found=Lore.All;Frames(1,new Keys{roll=true});Frames(5);
            Verify(host.found==Lore.All && host.s.touch[House.Shelf]==0,"new night keeps pages, resets the house");
        }
    }
    static void Text(){
        Verify(Lore.Pages.Length==House.Notes.Length,"a place for every page");
        Verify(Lore.All==(1<<Lore.Pages.Length)-1,"page mask");
        foreach(var p in Lore.Pages)foreach(char c in p.title+p.body+p.sign)Verify(c=='\n'||c>=32&&c<127,"unprintable letter in "+p.title);
    }
    public static void Run(){
        Text();foreach(int seed in new[]{205,206,7777,31337})Plan(seed);
        Visit();Session();
        Console.WriteLine("PASS house walls, stairs, loft, hidden room, reach, held night, shared use, reading and telescope");
    }
}
