using System;
using System.IO;
using System.Threading;

namespace Pond
{
    // The best night so far. Any win beats any loss.
    public struct Best
    {
        public bool any,won;
        public int seed,kills;
        public float time,hp;
        public Best(Night s){any=true;won=s.result>0;seed=s.g.seed;kills=s.kills;time=s.time;hp=s.hp;}
        public bool Beats(Best o){
            if(!any || !o.any)return any;
            if(won!=o.won)return won;
            if(!won)return time>o.time;
            return hp!=o.hp?hp>o.hp:kills>o.kills;
        }
        public string Summary=>won?"Won, bucket at "+Math.Ceiling(hp*100/Night.MaxHp)+"%, "+kills+" banished":"Lasted "+Saves.Clock(time);
    }

    // A night in progress, with what the session knows about it.
    public sealed class Run
    {
        public Night night;
        public bool shared;                    // A second witch helped at some point.
        public byte lessons;                   // Which first-time prompts are done.
    }

    // Two small files in the user's app data folder: what the player has found, and the night in progress.
    // Each is an envelope (magic, kind, version, length, payload, checksum). Damaged files are set
    // aside and the previous copy is used. Files from a newer game are left alone. The layout is
    // separate from Link.State, so the network format can change without breaking saves.
    public sealed class Saves
    {
        public const int Version=3;            // Raise this when a payload changes, and keep reading the old ones.
        const uint Magic=0x4b42434d;           // "MCBK"
        const int Header=11,Limit=1<<20;
        const byte ProfileKind=1,RunKind=2;
        const string ProfileName="profile.sav",RunName="night.sav";
        enum Read { Missing, Good, Damaged, Newer, Busy }
        public readonly string folder;
        public string trouble="";              // Shown on the title screen.
        public int found;
        public readonly Best[] best=new Best[2]; // Alone, together.
        public bool hasRun;
        public int runSeed;
        public float runTime;
        bool runLocked,pending;                // A newer game owns the file / a profile write failed.

        // MOON_SAVE_DIR keeps tests and second installs away from the real saves.
        public static string DefaultFolder{get{
            string own=Environment.GetEnvironmentVariable("MOON_SAVE_DIR");
            return !string.IsNullOrEmpty(own)?own:
                Path.Combine(Settings.Home,"MoonBucket");
        }}
        public static string Clock(float t)=>(int)t/60+":"+((int)t%60).ToString("00");
        public Saves(string folder=null){
            this.folder=folder??DefaultFolder;
            Locked(()=>MergeProfile());
            LoadRun();
        }

        // Profile.
        public void AddPages(int pages){
            if((pages&~found)==0)return;
            found|=pages;pending=true;Flush();
        }
        // True when this night is a new best.
        public bool Finish(Best night,bool shared){
            int i=shared?1:0;
            Flush();                           // Pick up a better night from another window first.
            if(!night.Beats(best[i]))return false;
            best[i]=night;pending=true;Flush();
            return true;
        }
        // Two windows on one PC share the profile, so every write merges with what is on disk.
        public void Flush(){
            if(!pending)return;
            Locked(()=>{
                var state=MergeProfile();
                if(state==Read.Newer || state==Read.Busy)return;
                pending=!Write(ProfileName,ProfileKind,w=>{
                    w.Write(found);
                    foreach(var b in best){
                        w.Write(b.any);w.Write(b.won);w.Write(b.seed);w.Write(b.kills);w.Write(b.time);w.Write(b.hp);
                    }
                });
            });
        }
        Read MergeProfile(){
            int pages=0;var nights=new Best[2];
            var state=Fetch(ProfileName,ProfileKind,(r,version)=>{
                int p=r.ReadInt32();var n=new Best[2];
                for(int i=0;i<2;i++)n[i]=new Best{any=r.ReadBoolean(),won=r.ReadBoolean(),seed=r.ReadInt32(),
                    kills=Int(r,0,int.MaxValue),time=Float(r,0,1e6f),hp=Float(r,0,Night.MaxHp)};
                pages=p&Lore.All;nights=n;
            });
            if(state==Read.Good){
                found|=pages;
                for(int i=0;i<2;i++)if(nights[i].Beats(best[i]))best[i]=nights[i];
            }
            if(state==Read.Damaged)trouble="Your pages and best nights could not be read. Starting fresh.";
            if(state==Read.Newer)trouble="Your saves are from a newer version. Progress will not be saved.";
            return state;
        }

        // The night in progress.
        public bool SaveRun(Run run){
            bool ok=!runLocked && Write(RunName,RunKind,w=>PutRun(w,run));
            if(ok)Note(run);
            return ok;
        }
        void Note(Run run){hasRun=run!=null;runSeed=hasRun?run.night.g.seed:0;runTime=hasRun?run.night.time:0;}
        public Run LoadRun(){
            Run run=null;
            var state=Fetch(RunName,RunKind,(r,version)=>run=GetRun(r,version));
            runLocked=state==Read.Newer;
            if(state!=Read.Good)run=null;
            if(state==Read.Damaged)trouble="Your saved night was damaged and could not be opened.";
            if(state==Read.Busy){           // Still there, so keep offering it.
                trouble="Your saved night could not be read. Try again.";hasRun=true;return null;
            }
            if(state==Read.Newer)trouble="Your saves are from a newer version. Progress will not be saved.";
            Note(run);
            return run;
        }
        public void ClearRun(){
            if(runLocked)return;
            hasRun=false;
            // The spare goes first, so a finished night cannot come back from it.
            try{string path=Path.Combine(folder,RunName);File.Delete(path+".bak");File.Delete(path);}
            catch(Exception ex) when(FileTrouble(ex)){trouble="Could not clear the finished night.";}
        }

        // Files.
        static bool FileTrouble(Exception ex)=>ex is IOException || ex is UnauthorizedAccessException ||
            ex is System.Security.SecurityException || ex is NotSupportedException || ex is ArgumentException;
        static void Locked(Action work){
            // On Linux "Local" would only cover windows started from the same terminal.
            string scope=Environment.OSVersion.Platform==PlatformID.Unix?"Global\\"+Environment.UserName:"Local\\";
            using(var gate=new Mutex(false,scope+"MoonBucketProfile")){
                bool mine;
                try{mine=gate.WaitOne(500);}catch(AbandonedMutexException){mine=true;}
                try{work();}finally{if(mine)gate.ReleaseMutex();}
            }
        }
        Read Fetch(string name,byte kind,Action<BinaryReader,int> parse){
            string path=Path.Combine(folder,name);
            var state=Open(path,kind,parse);
            if(state!=Read.Missing && state!=Read.Damaged)return state;
            if(state==Read.Damaged)try{
                File.Delete(path+".bad");File.Move(path,path+".bad");
            }catch(Exception ex) when(FileTrouble(ex)){}
            var spare=Open(path+".bak",kind,parse);
            return spare==Read.Missing?state:spare;
        }
        static Read Open(string path,byte kind,Action<BinaryReader,int> parse){
            byte[] bytes;
            try{
                if(!File.Exists(path))return Read.Missing;
                if(new FileInfo(path).Length>Limit)return Read.Damaged;
                bytes=File.ReadAllBytes(path);
            }catch(Exception ex) when(FileTrouble(ex)){return Read.Busy;}
            // Anything can come out of a bad file, including a seed that will not build a clearing.
            try{
                using(var r=new BinaryReader(new MemoryStream(bytes))){
                    if(r.ReadUInt32()!=Magic || r.ReadByte()!=kind)return Read.Damaged;
                    int version=r.ReadUInt16(),length=r.ReadInt32();
                    if(length!=bytes.Length-Header-4 || BitConverter.ToUInt32(bytes,bytes.Length-4)!=Sum(bytes,bytes.Length-4))return Read.Damaged;
                    if(version>Version)return Read.Newer;
                    if(version<1)return Read.Damaged;
                    parse(r,version);
                    return r.BaseStream.Position==Header+length?Read.Good:Read.Damaged;
                }
            }catch(Exception){return Read.Damaged;}
        }
        bool Write(string name,byte kind,Action<BinaryWriter> write){
            string path=Path.Combine(folder,name),draft=path+"."+System.Diagnostics.Process.GetCurrentProcess().Id+".tmp";
            try{
                byte[] bytes;
                using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){
                    w.Write(Magic);w.Write(kind);w.Write((ushort)Version);w.Write(0);write(w);
                    ms.Position=Header-4;w.Write((int)ms.Length-Header);ms.Position=ms.Length;
                    w.Flush();w.Write(Sum(ms.GetBuffer(),(int)ms.Length));
                    bytes=ms.ToArray();
                }
                Directory.CreateDirectory(folder);
                // Swap whole files, so a crash leaves either the old one or the new one.
                File.WriteAllBytes(draft,bytes);
                if(File.Exists(path))File.Replace(draft,path,path+".bak",true);else File.Move(draft,path);
                if(!runLocked)trouble="";
                return true;
            }catch(Exception ex) when(FileTrouble(ex)){
                trouble="Could not write your save. Check disk space and permissions.";
                try{File.Delete(draft);}catch(Exception e) when(FileTrouble(e)){}
                return false;
            }
        }
        // CRC-32.
        static uint Sum(byte[] bytes,int n){
            uint c=~0u;
            for(int i=0;i<n;i++){c^=bytes[i];for(int k=0;k<8;k++)c=(c>>1)^((c&1)!=0?0xedb88320u:0);}
            return ~c;
        }

        // Payloads. Checks.cs fills every field of a night and fails if one does not survive the trip.
        static int Int(BinaryReader r,int low,int high){
            int v=r.ReadInt32();if(v<low || v>high)throw new InvalidDataException();return v;
        }
        static float Float(BinaryReader r,float low=-1e6f,float high=1e6f){
            float v=r.ReadSingle();if(!(v>=low && v<=high))throw new InvalidDataException();return v;
        }
        static void Put(BinaryWriter w,V v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
        static V Get(BinaryReader r)=>new V(Float(r),Float(r),Float(r));
        static void PutRun(BinaryWriter w,Run run){
            var s=run.night;
            w.Write(run.shared);w.Write(run.lessons);
            w.Write(s.g.seed);w.Write(s.round);w.Write(s.count);w.Write(s.stone);w.Write(s.tech);w.Write(s.carrier);
            w.Write(s.result);w.Write(s.next);w.Write(s.kills);w.Write(s.spent);w.Write(s.freight);w.Write(s.summonId);
            w.Write(s.wide);w.Write(s.used);w.Write(s.cranking);w.Write(s.cargo);
            w.Write(s.time);w.Write(s.hp);w.Write(s.ward);w.Write(s.lift);w.Write(s.goal);w.Write(s.rise);w.Write(s.home);w.Write(s.dwell);
            Put(w,s.turnip);
            foreach(float gate in s.gates)w.Write(gate);
            foreach(int stone in s.pile)w.Write(stone);
            w.Write(s.touch.Length);w.Write(s.touch);
            w.Write(s.rock.Length);foreach(int hits in s.rock)w.Write((byte)hits);
            w.Write(s.slings.Length);
            foreach(var a in s.slings){
                Put(w,a.pos);Put(w,a.beam);w.Write(a.mount);w.Write(a.shots);w.Write(a.heading);w.Write(a.cool);w.Write(a.bolt);
            }
            w.Write(s.players.Length);
            foreach(var p in s.players){
                Put(w,p.pos);Put(w,p.beam);w.Write(p.yaw);w.Write(p.pitch);w.Write(p.cool);w.Write(p.spark);w.Write(p.verticalSpeed);
                w.Write(p.bag);w.Write(p.shot);w.Write(p.carryPose);w.Write(p.chop);w.Write(p.cast);
                w.Write(p.riding);w.Write(p.pick);w.Write(p.hit);w.Write(p.grounded);
            }
            w.Write(s.foes.Count);
            foreach(var f in s.foes){
                w.Write(f.id);w.Write(f.lane);w.Write(f.kind);w.Write(f.z);w.Write(f.hp);w.Write(f.flash);w.Write(f.age);w.Write(f.cast);w.Write(f.fuse);
                w.Write(f.reinforced);w.Write(f.summoned);
            }
        }
        static Run GetRun(BinaryReader r,int version){
            var run=new Run{shared=r.ReadBoolean(),lessons=r.ReadByte()};
            var s=run.night=new Night(r.ReadInt32(),r.ReadInt32());
            int seats=s.players.Length-1;
            s.count=Int(r,1,s.players.Length);s.stone=Int(r,0,int.MaxValue);s.tech=Int(r,0,(1<<Night.TechNames.Length)-1);s.carrier=Int(r,-1,seats);
            s.result=Int(r,0,0);s.next=Int(r,0,s.g.knocks.Count);s.kills=Int(r,0,int.MaxValue);s.spent=Int(r,0,int.MaxValue);
            s.freight=Int(r,0,int.MaxValue);s.summonId=Int(r,0,int.MaxValue);
            s.wide=r.ReadBoolean();s.used=r.ReadBoolean();s.cranking=r.ReadBoolean();s.cargo=r.ReadBoolean();
            float deep=Grove.Depth*Grove.Levels;
            s.time=Float(r,0);s.hp=Float(r,.0001f,Night.MaxHp);s.ward=Float(r,0);s.lift=Float(r,deep,0);s.goal=Float(r,deep,0);
            s.rise=Float(r,0,1);s.home=Float(r,deep,0);s.dwell=Float(r);s.turnip=Get(r);
            for(int i=0;i<s.gates.Length;i++)s.gates[i]=Float(r,0,100);
            for(int i=0;i<s.pile.Length;i++)s.pile[i]=Int(r,0,int.MaxValue);
            Int(r,s.touch.Length,s.touch.Length);for(int i=0;i<s.touch.Length;i++)s.touch[i]=r.ReadByte();
            // Mines saved before version 3 were open tunnels. Those nights go on with a fresh mine.
            if(version<3)r.ReadBytes(Int(r,0,4096));
            // A clearing that no longer matches its seed cannot be continued.
            else Int(r,s.rock.Length,s.rock.Length);
            for(int i=0;version>=3 && i<s.rock.Length;i++)if((s.rock[i]=r.ReadByte())>s.g.rocks[i].hits)throw new InvalidDataException();
            Int(r,s.slings.Length,s.slings.Length);
            foreach(var a in s.slings){
                a.pos=Get(r);a.beam=Get(r);a.mount=Int(r,-1,seats);a.shots=r.ReadInt32();a.heading=Float(r);a.cool=Float(r);a.bolt=Float(r);
            }
            Int(r,s.players.Length,s.players.Length);
            foreach(var p in s.players){
                p.pos=Get(r);p.beam=Get(r);p.yaw=Float(r);p.pitch=Float(r);p.cool=Float(r);p.spark=Float(r);p.verticalSpeed=Float(r);
                p.bag=Int(r,0,int.MaxValue);p.shot=r.ReadInt32();p.carryPose=Float(r);p.chop=r.ReadByte();p.cast=r.ReadByte();
                p.riding=r.ReadBoolean();p.pick=r.ReadBoolean();p.hit=r.ReadBoolean();p.grounded=r.ReadBoolean();
            }
            for(int n=Int(r,0,4096);n>0;n--)s.foes.Add(new Pest{id=r.ReadInt32(),lane=Int(r,0,1),kind=Int(r,0,Pest.Bird),
                z=Float(r),hp=Float(r),flash=Float(r),age=Float(r),cast=Float(r),fuse=Float(r),reinforced=r.ReadBoolean(),summoned=r.ReadBoolean()});
            if(version<2)s.Rejoin();
            if(version<3)s.Resettle();
            return run;
        }
    }

    public sealed partial class Play
    {
        public const float SaveEvery=10;       // Seconds between autosaves, and the shortest night worth keeping.
        Saves saves;                           // The players turn this on. Scripted tests leave it off.
        public Saves Saved=>saves;
        public bool CanContinue=>saves!=null && saves.hasRun;
        public bool newBest;                   // The night that just ended beat the old one.
        Night watched;bool shared;float saveClock;
        public void Remember(Saves store){saves=store;found|=store.found;}

        public bool Keeps=>saves!=null && me==0 && lesson==null && s!=null && s.time>=SaveEvery;   // Leaving now loses nothing.
        // The saved night, alone or with a gate open so a partner can join it again.
        // It starts paused, so nobody is dropped into the middle of a fight.
        public void Continue(Func<IGate> gate=null){
            if(saves==null)return;
            var run=saves.LoadRun();
            if(run==null){status="";return;}   // The title screen shows what went wrong.
            if(gate==null)Solo();else HostAt(gate);
            if(link==null)return;
            s=run.night;pause=true;if(s.count>1)s.Disconnect();
            seed=s.g.seed;round=s.round;opening=-1;
            var p=s.players[me];
            yaw=p.yaw;pitch=p.pitch;eye=p.Eye;dir=V.Aim(yaw,pitch);
            moved=(run.lessons&1)!=0;cast=(run.lessons&2)!=0;mined=(run.lessons&4)!=0;fired=(run.lessons&8)!=0;
            watched=s;shared=run.shared;newBest=false;saveClock=0;
        }
        // Called as the session closes and every few seconds. Only the host keeps the night.
        void SaveNight(){
            saveClock=0;
            if(saves==null)return;
            saves.Flush();
            // A new night takes the save slot only once it is under way, so a stray start loses nothing.
            if(me!=0 || lesson!=null || s==null || s.result!=0 || s.time<SaveEvery)return;
            saves.SaveRun(new Run{night=s,shared=shared||s.count>1,lessons=(byte)((moved?1:0)|(cast?2:0)|(mined?4:0)|(fired?8:0))});
        }
        // Follow the current night from the end of every frame.
        void Keep(float dt){
            if(saves==null)return;
            saves.AddPages(found);
            if(lesson!=null)return;         // A lesson is neither a best night nor one to continue.
            if(s.result==0){
                if(watched!=s){watched=s;shared=newBest=false;saveClock=0;}
                shared|=s.count>1;
                if((saveClock+=dt)>=SaveEvery)SaveNight();
            }else if(watched==s){
                // Only a night this witch played counts, not one she joined after the end.
                watched=null;newBest=saves.Finish(new Best(s),shared);
                if(me==0)saves.ClearRun();
            }
        }
    }
}
