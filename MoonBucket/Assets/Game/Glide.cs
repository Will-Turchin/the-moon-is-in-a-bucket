using System;
using System.Collections.Generic;

namespace Pond
{
    // Hides the trip to the host and back from the guest. Her own steps are predicted: start from
    // the host's last word and replay the controls it had not heard yet. Everything else is drawn
    // a moment in the past, between two snapshots, so uneven arrivals do not show.
    // This only changes what the guest sees. The host still decides everything.
    public sealed class Glide
    {
        struct Pace{public V pos;public float yaw,pitch;}
        class Frame{
            public double at;
            public float lift;
            public V turnip;
            public Pace other;
            public bool riding;
            public readonly Dictionary<int,V> foes=new Dictionary<int,V>();     // z, age, fuse
        }
        struct Step{public uint seq;public double at;public float dt;public Orders c;}
        const float Tick=1f/60,Held=.12f,Reach=.7f;     // Stop guessing once the host falls silent.
        readonly List<Frame> frames=new List<Frame>();
        readonly List<Step> steps=new List<Step>();
        readonly Queue<(double now,double ahead)> window=new Queue<(double now,double ahead)>();
        double now,offset,lead,high;
        bool synced,led,fresh,shown;
        Night night;
        uint acked;
        // The host's last word on this witch.
        V pos,error,last;
        float fall;
        bool grounded;
        int stance;
        public float Trip;       // Smoothed round trip in seconds.

        static int Stance(Night s,int me)=>s.players[me].riding?1:s.Seat(me)!=null?2:0;
        // Called for every snapshot, straight after it was written into the night.
        public void Capture(Night s,int me,uint clock,uint ack){
            if(s!=night){night=s;frames.Clear();window.Clear();synced=shown=false;error=default;}
            var them=s.players[1-me];
            var f=new Frame{at=clock*(double)Tick,lift=s.lift,turnip=s.turnip,riding=them.riding,
                other=new Pace{pos=them.pos,yaw=them.yaw,pitch=them.pitch}};
            foreach(var foe in s.foes)f.foes[foe.id]=new V(foe.z,foe.age,foe.fuse);
            frames.Add(f);
            if(frames.Count>90)frames.RemoveAt(0);
            var p=s.players[me];
            pos=p.pos;fall=p.verticalSpeed;grounded=p.grounded;
            int now=Stance(s,me);
            if(now!=stance)shown=false;
            stance=now;fresh=true;
            foreach(var step in steps)if(step.seq==ack){
                // The host holds each order for a varying number of its own ticks. Compare clocks
                // instead of counting orders, or a steady run would shiver by up to a tick.
                double gap=f.at-step.at;
                if(!led){led=true;lead=gap;}
                lead+=(gap-lead)*.05;
                lead=Math.Max(gap-.05,Math.Min(gap+.05,lead));
                if(ack!=acked)Trip+=((float)(this.now-step.at)-Trip)*(Trip==0?1:.1f);
                break;
            }
            acked=ack;
        }
        public void Push(uint seq,Orders c,float dt){
            steps.Add(new Step{seq=seq,at=now,dt=Math.Min(Held,dt),c=c});
        }
        public void Advance(float dt){
            now+=dt;error=error*(float)Math.Exp(-12*dt);
            if(frames.Count==0)return;
            // Trail the newest snapshot by just enough that the next one has always arrived.
            double ahead=frames[frames.Count-1].at-now,low=ahead;high=ahead;
            window.Enqueue((now,ahead));
            while(window.Peek().now<now-1)window.Dequeue();
            foreach(var w in window){low=Math.Min(low,w.ahead);high=Math.Max(high,w.ahead);}
            double want=Math.Max(low,high-Held),slew=dt*.15;
            if(!synced || Math.Abs(want-offset)>.3){synced=true;offset=want;}
            else offset+=Math.Max(-slew,Math.Min(slew,want-offset));
        }
        static float Turn(float a,float b,float t){
            float d=(b-a)%360;if(d>180)d-=360;if(d< -180)d+=360;
            return a+d*t;
        }
        // A jump too far to have been walked is a step onto the lift or off a sling.
        static V Between(V a,V b,float t)=>(b-a).Len>1.2f?b:a+(b-a)*t;
        public void Apply(Night s,int me){
            if(s!=night || frames.Count==0)return;
            Predict(s,me);
            Trail(s,me);
        }
        void Predict(Night s,int me){
            var p=s.players[me];
            var newest=frames[frames.Count-1];
            s.lift=newest.lift;p.pos=pos;p.verticalSpeed=fall;p.grounded=grounded;
            double from=led?newest.at-lead:now;
            while(steps.Count>0 && steps[0].seq<=acked && steps[0].at<Math.Min(from,now-1))steps.RemoveAt(0);
            float guessed=0;
            if(stance==0 && s.result==0)foreach(var step in steps){
                bool unheard=step.seq>acked;
                if(!led && !unheard)continue;
                float left=(float)Math.Min(step.dt,step.at-from);
                if(unheard)left=Math.Max(left,.001f);
                if((guessed+=left)>Reach)break;
                bool jump=unheard && step.c.jump && s.time>0;
                p.yaw=step.c.yaw;
                for(;left>0;left-=Tick){
                    float h=Math.Min(left,Tick);
                    s.Walk(me,step.c,h);s.Fall(me,jump,h);jump=false;
                }
            }
            if(fresh){
                // Keep the picture still when the host corrects a guess, then ease over to it.
                error=shown?last-p.pos:default;
                if(error.Len>1.2f)error=default;
                fresh=false;
            }
            p.pos+=stance==0?error:default;
            last=p.pos;shown=true;
            if(steps.Count>0){
                var c=steps[steps.Count-1].c;p.yaw=c.yaw;p.pitch=c.pitch;
                if(s.Seat(me)!=null)s.Seat(me).heading=c.yaw;
            }
        }
        void Trail(Night s,int me){
            double at=now+offset;
            int i=frames.Count-1;
            while(i>0 && frames[i].at>at)i--;
            var a=frames[i];var b=frames[Math.Min(i+1,frames.Count-1)];
            float t=b.at>a.at?(float)Math.Max(0,Math.Min(1,(at-a.at)/(b.at-a.at))):1;
            var newest=frames[frames.Count-1];
            s.lift=a.lift+(b.lift-a.lift)*t;
            var them=s.players[1-me];
            if(a.riding==b.riding)them.pos=Between(a.other.pos,b.other.pos,t);else them.pos=b.other.pos;
            them.yaw=Turn(a.other.yaw,b.other.yaw,t);them.pitch=a.other.pitch+(b.other.pitch-a.other.pitch)*t;
            if(s.Seat(1-me)!=null)s.Seat(1-me).heading=them.yaw;
            // A rider stands on the deck she sees.
            if(stance==1){var p=s.players[me];p.pos.y=pos.y-newest.lift+s.lift;last=p.pos;}
            s.turnip=s.carrier>=0?s.players[s.carrier].pos:Between(a.turnip,b.turnip,t);
            var before=frames[Math.Max(0,frames.Count-2)];
            foreach(var foe in s.foes){
                if(foe.kind==Pest.Bird){
                    // Birds are too quick to aim at in the past. Fly them to where the shot will land.
                    float age=newest.foes[foe.id].y,ahead=(float)(now+high-newest.at)+Trip;
                    bool flying=before.foes.TryGetValue(foe.id,out var was) && was.y<age;
                    foe.age=age+(flying?Math.Max(0,Math.Min(.3f,ahead)):0);
                    continue;
                }
                if(!b.foes.TryGetValue(foe.id,out var y))continue;
                if(!a.foes.TryGetValue(foe.id,out var x))x=y;
                V m=x+(y-x)*t;
                foe.z=m.x;foe.age=m.y;foe.fuse=m.z;
            }
        }
    }
}
