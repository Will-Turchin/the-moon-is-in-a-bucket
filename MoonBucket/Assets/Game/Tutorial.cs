using System;
using System.Collections.Generic;

namespace Pond
{
    // The guided night. A normal Night with its clock held: this class decides when spirits
    // come, watches the ordinary rules for each step to be met and never lets the bucket break.
    public sealed class Lesson
    {
        public enum Step { Walk, Defend, Sling, Mine, Bank, Build, Research, Knock }
        public const int Steps=8, Haul=Night.Pack;
        public const float Praise=1.6f;
        const float Quiet=20, Loud=34.1f;       // Night times that give the preparation and wave music.
        const float SafeHp=Night.MaxHp*.4f;
        const int Seed=205;                    // One layout, so every step is known to work on it.
        static readonly string[] titles={"Find your feet","Defend the bucket","Use the sling","Mine Witchstone",
            "Bank it","Build a gate","Research an upgrade","Hold off the knock"};
        static readonly string[] praises={"Good. Something is coming.","Banished. Two casts fell an Acorn.",
            "It will now fire down that path by itself.","That is a full bag.","Banked. You can spend it now.",
            "Spirits must chew through that first.","Learned. It lasts all night.",""};
        public readonly int seed;              // The seed chosen on the title screen, put back afterwards.
        public Step at;
        public float praise;                   // Above zero while a finished step is being acknowledged.
        public int mined;
        float walked,turned,age,lastYaw;
        int lastBag,ids=500;
        bool built,cleared,started;
        V last;
        Queue<Spawn> wave;

        public Lesson(int seed){this.seed=seed;}
        // The sling starts turned away from both paths, or it would do the first steps for her.
        public static Night Begin()=>new Night(Seed){held=true,time=Quiet,stone=0,heading=180};
        bool Fighting(Night s)=>s.foes.Count>0 || (wave!=null && wave.Count>0);
        static bool Outside(Night s)=>s.players[0].pos.y>-1 && !s.Hushed;
        static bool Covered(Night s){
            V d=(s.g.pads[s.g.first]-s.slings[0].pos).Flat;
            return V.Aim(s.heading).Dot(d.Unit)>Math.Cos(s.Arc*Math.PI/180);
        }
        void Muster(params Spawn[] spirits){wave=new Queue<Spawn>(spirits);age=0;}
        static Spawn One(float at,int lane,int kind=0)=>new Spawn{at=at,lane=lane,kind=kind};

        // Runs after every tick of the night.
        public void After(Night s,float dt){
            if(s.result!=0)return;
            var p=s.players[0];int lane=s.g.first;
            if(!started){started=true;last=p.pos;lastYaw=p.yaw;}
            walked+=(p.pos-last).Flat.Len;last=p.pos;
            turned+=Math.Abs((p.yaw-lastYaw+540)%360-180);lastYaw=p.yaw;
            mined+=Math.Max(0,p.bag-lastBag);lastBag=p.bag;
            foreach(float gate in s.gates)built|=gate>0;
            s.hp=Math.Max(s.hp,SafeHp);
            if(praise>0){
                if((praise-=dt)<=0)Next(s);
                return;
            }
            bool done=false;
            switch(at){
                case Step.Walk:done=walked>3 && turned>40;break;
                case Step.Defend:
                    if(wave==null){if(Outside(s))Muster(One(.5f,lane),One(4,lane));}
                    else done=!Fighting(s);
                    break;
                case Step.Sling:
                    if(wave==null){if(s.Seat(0)!=null)Muster(One(.5f,lane),One(2,lane),One(3.5f,lane));}
                    else cleared|=!Fighting(s);
                    done=cleared && s.Seat(0)==null && Covered(s);
                    break;
                case Step.Mine:done=mined>=Haul;break;
                case Step.Bank:done=p.bag==0 && s.freight==0;break;
                // Stone spent early or a skipped step must never leave the witch stuck.
                case Step.Build:done=built;if(!done)s.stone=Math.Max(s.stone,Night.GateCost);break;
                case Step.Research:done=s.tech!=0;if(!done)s.stone=Math.Max(s.stone,8);break;
                case Step.Knock:
                    if(wave==null){
                        // The toadstool is slower down the lane, so it starts early to arrive in the crowd.
                        if(Outside(s))Muster(One(1,lane),One(2.7f,lane,Pest.Toadstool),One(3,lane),One(5,lane),
                            One(7.6f,lane),One(10,1-lane),One(12,1-lane));
                    }else if(!Fighting(s))s.result=1;
                    break;
            }
            if(wave!=null && !s.Hushed){
                age+=dt;
                while(wave.Count>0 && wave.Peek().at<=age){var a=wave.Dequeue();s.Summon(++ids,a.lane,a.kind);}
            }
            s.time=Fighting(s)?Loud:Quiet;
            if(done)praise=Praise;
        }
        void Next(Night s){
            at++;praise=0;wave=null;cleared=false;
            s.hp=Night.MaxHp;s.time=Quiet;
        }
        public void Skip(Night s){
            if(s.result!=0)return;
            s.foes.Clear();
            if(at==Step.Knock){s.result=1;return;}
            if(at<=Step.Sling && s.Seat(0)==null)s.heading=(s.g.pads[s.g.first]-s.slings[0].pos).Yaw;
            // There is nothing to bank if nothing was mined.
            if(at==Step.Mine && s.players[0].bag+s.freight==0)at++;
            Next(s);
        }

        public string Title=>titles[(int)at];
        public string Progress(Night s)=>at==Step.Mine?Math.Min(mined,Haul)+" / "+Haul:
            Fighting(s)?s.foes.Count+(s.foes.Count==1?" spirit":" spirits"):"";
        // What to do right now, in the player's own controls. Two lines on the card at most.
        public string Text(Night s,bool pad,Settings set){
            if(praise>0)return praises[(int)at];
            var p=s.players[0];
            string use=pad?"A":set.Name(Act.Use),drop=pad?"B":set.Name(Act.Drop),
                fire=pad?"RT":set.keys[(int)Act.Cast]==Settings.LeftClick?"left mouse":set.Name(Act.Cast);
            bool below=p.pos.y< -6,surface=at!=Step.Mine && at!=Step.Bank && at!=Step.Research;
            if(s.carrier==0)return "Your hands are full. Press "+drop+" to put the turnip down for now.";
            if(p.riding)return s.goal==0?"Going up. The lift brings the banked Witchstone with it.":"Going down to B1. You can look around on the way.";
            if(House.Inside(p.pos) && at!=Step.Research)return "The night waits while you are indoors. Step back out into the clearing to carry on.";
            if(s.Seat(0)!=null && at!=Step.Sling && at!=Step.Knock && at!=Step.Research)return "Press "+use+" to leave the sling.";
            if(surface && p.pos.y< -1)return "This one is up in the clearing. Go to the lift and press "+use+" to ride up, or to call it if it is away.";
            switch(at){
                case Step.Walk:return pad?"Move with the left stick and look around with the right stick. RB jumps.":
                    "Move with "+set.Name(Act.Forward)+" "+set.Name(Act.Left)+" "+set.Name(Act.Back)+" "+set.Name(Act.Right)+" and look around with the mouse. "+set.Name(Act.Jump)+" jumps.";
                case Step.Defend:return "Acorns are coming down the "+Side(s)+" path to gnaw the bucket. Aim at them and hold "+fire+" to cast.";
                case Step.Sling:
                    if(s.Seat(0)==null)return cleared?"It is facing the wrong way. Get back on, aim down the "+Side(s)+" path, then leave it.":
                        "The sling hits harder than your wand. Walk up to it and press "+use+" to get on.";
                    return cleared?"Left alone, a sling fires where it points. Aim down the "+Side(s)+" path and press "+use+" to leave.":
                        "Aim down the "+Side(s)+" path and hold "+fire+" to fire until it is clear.";
                case Step.Mine:
                    if(!below)return "Gates and upgrades cost Witchstone. Take the lift behind the bucket: press "+use+" to ride, or to call it.";
                    return "Gems lie buried in the stone. Hold "+fire+" to dig toward the marker, and break gems until your bag holds "+Haul+".";
                case Step.Bank:
                    if(!below)return s.Moving?"The lift is on its way up with your Witchstone.":"Your Witchstone is still below. Go to the lift and press "+use+" to bring it up.";
                    if(s.Moving)return "The lift is moving. Your Witchstone is banked when it reaches the clearing.";
                    if(p.bag>0)return "Carry your bag back to the lift. Stepping onto the deck empties it"+(s.lift!=Grove.Depth?". Press "+use+" to call the lift.":".");
                    return "Now it must reach the clearing. Press "+use+" to ride up with it, or "+drop+" to send it up alone.";
                case Step.Build:return "Stand by the marked gold posts and press "+(pad?"X":set.Name(Act.Build))+". A wicker gate costs "+Night.GateCost+" and holds spirits in front of the sling.";
                case Step.Research:return "Press "+(pad?"D-pad up":set.Name(Act.Research))+" to open the research board, then "+(pad?"press A on a card with a gold price.":"click a gold price to buy it.")+" Try Reinforced Wicker.";
                default:return "Everything at once. Your gate and sling will help. Shoot the glowing toadstool while it is in a crowd.";
            }
        }
        static string Side(Night s)=>s.g.first==0?"west":"east";
        // Where to go for this step. False when there is nowhere to go, or she is already there.
        public bool Marker(Night s,out V target,out string label){
            var p=s.players[0];target=default;label="";
            if(praise>0 || p.riding || s.carrier==0)return false;
            int level=Grove.Level(p.pos.y);
            bool below=level>0,nearLift=(p.pos.Flat-Grove.Dock).Len<3.65f;
            void Lift(string name,out V to,out string text){to=Grove.Dock.Up(level*Grove.Depth+1.35f);text=name;}
            if(at==Step.Mine && level==1){
                if(p.bag>=s.PackSize)return false;
                float best=0;bool found=false;
                for(int i=0;i<s.rock.Length;i++){
                    var r=s.g.rocks[i];
                    if(r.level!=1 || s.rock[i]<=0 || r.Matrix)continue;
                    float d=(r.Pos-p.pos).Flat.Len;
                    if(d<3.2f)return false;
                    if(!found || d<best){found=true;best=d;target=r.Pos.Up(1.6f);label="Gem";}
                }
                return found;
            }
            if(at==Step.Mine || (at==Step.Bank && !s.Moving) || (below && at!=Step.Research)){
                Lift(at==Step.Bank && p.bag>0?"Deposit":"Lift",out target,out label);
                return !nearLift;
            }
            if(at==Step.Sling && s.Seat(0)==null){
                target=s.slings[0].pos.Up(2.03f);label="Sling";
                return (p.pos-s.slings[0].pos).Len>=2.7f;
            }
            if(at==Step.Build){
                int k=s.g.first+2;
                target=s.g.pads[k].Up(1.96f);label="Build";
                return s.Pad(p.pos)!=k;
            }
            if((at==Step.Defend || at==Step.Knock) && s.foes.Count>0 && s.Seat(0)==null){
                Pest f=s.foes[0];foreach(var o in s.foes)if(o.z<f.z)f=o;
                target=f.z>Pest.Edge?s.g.Path(f.lane,Pest.Edge).Up(2):f.Target(s.g).Up(1);   // Until then, where it will appear.
                label=f.kind==Pest.Toadstool?"Toadstool":"Acorn";
                return true;
            }
            return false;
        }
    }

    public sealed partial class Play
    {
        public Lesson lesson;                  // Set only during the guided night.
        // Solo and off the network. Opens no port, so it also runs beside a hosted game.
        public void StartLesson(){
            CloseSession();
            link=new Link();me=0;solo=true;round=0;clock=0;moved=cast=mined=fired=false;
            lesson=new Lesson(seed);
            s=Lesson.Begin();eye=s.players[0].Eye;dir=V.Aim(0);status="";
        }
        void EndLesson(){
            if(lesson==null)return;
            seed=lesson.seed;lesson=null;
        }
        // Skipping, replaying and moving on. True when the session was replaced.
        bool Guided(ref Keys k,bool mapped){
            if(lesson==null || s==null)return false;
            bool over=s.result!=0;
            bool again=over && (k.back || mapped&&k.controls.upgrade);
            bool real=!again && (over?k.replay||k.roll:pause&&k.roll);
            k.roll=k.replay=false;
            // A button still held from the last shot should not close the result.
            if(over && s.rise<.3f)return false;
            if(again){StartLesson();return true;}
            if(real){Solo();return true;}
            if(!over && !pause && !help && !Rapt && (k.back || (k.padEdge&8)!=0))lesson.Skip(s);
            return false;
        }
    }

    public abstract partial class View
    {
        void Coach(Play app){
            if(app.researchPage)return;
            var s=app.s;var lesson=app.lesson;bool pad=app.pad.active;
            if(!app.help && lesson.Marker(s,out V target,out string label))Guide(target,label,Mint,true);
            const float x=236,y=580,w=680;
            bool done=lesson.praise>0;
            Panel(x,y,w,122,done?Mint:Gold);
            Text(x+20,y+9,lesson.Title,22,done?Mint:Gold);
            for(int i=0;i<Lesson.Steps;i++){
                bool past=i<(int)lesson.at || (done && i==(int)lesson.at);
                Dot(x+w-140+i*17,y+22,past?Mint:i==(int)lesson.at?Gold:0x66547a,i==(int)lesson.at?6:4);
            }
            string progress=done?"":lesson.Progress(s);
            if(progress!="")Text(x+w-160-Measure(progress,18),y+12,progress,18,Ore);
            Wrap(x+20,y+42,lesson.Text(s,pad,app.settings),19,Cream,w-40);
            Text(x+20,y+96,pad?"D-pad right   Skip step        D-pad down, then Y   Skip tutorial":
                "Backspace   Skip step        Esc, then "+Bound(Act.Seed)+"   Skip tutorial",15,Faded);
        }
    }
}
