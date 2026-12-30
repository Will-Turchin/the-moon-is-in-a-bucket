using System;
using System.Collections.Generic;
using static System.Math;

namespace Pond {
    // The trailer's clock. Old Stump and Under Quartz both run at 144 beats a minute, so at 60 fps
    // a beat is exactly 25 frames and a bar exactly 100. Every cut and every blow lands on that grid.
    public static class Reel {
        public const int Fps=60,Beat=25,Bar=100,Bars=48,Frames=Bar*Bars;
    }
    // What the camera does at one instant.
    public struct Lens {
        public V eye,target;
        public float fov,roll;                  // Vertical degrees. Roll in degrees, clockwise.
        public float focus,aperture;            // Metres to the sharp plane, and lens radius in metres. Zero aperture is a pinhole.
    }
    // What the print does to the picture afterwards. Plain is neutral.
    public struct Look {
        public float exposure,bloom,saturation,contrast,vignette,aberration,grain,rays;
        public float flash,fade,bars;           // Flash to white, fade to black, and 1 for a 2.39:1 frame, 0 for the full 16:9.
        public V lift,tint;                     // Added to the shadows, multiplied into the lights.
        public float clarity;                   // Below one the mist thins.
        public static Look Plain=>new Look{exposure=1,bloom=.5f,saturation=1,contrast=1,vignette=.25f,grain=.02f,rays=.3f,tint=new V(1,1,1),clarity=.8f};
    }

    public abstract partial class View {
        // One shot. A take owns its own night and rebuilds everything at the cut, so any take
        // renders identically alone or in sequence. That is what makes the film repeatable.
        protected abstract class Take {
            public string id=>GetType().Name;
            public int start,length;            // Frames, set by the cutlist.
            public View v;
            public Night s;                     // Set in Build.
            public int Preroll=30;              // Steps run unseen before the first frame, at negative times.
            public bool Cast;                   // Draw s.players in third person, with their tools and spells.
            public int Pov=-1;                  // Or see through this witch's eyes, hands and all.
            // Once, at the cut. Make the night and place everything. t is 0 at the first visible frame.
            public abstract void Build();
            // Once per 60 Hz frame, in order, including preroll. The only place that may change state.
            public virtual void Step(float t){}
            // The rest may run many times a frame at fractional times for motion blur and depth of
            // field, so they must be pure functions of t.
            public abstract void Shoot(float t,ref Lens lens);
            public virtual Moon.Cue? Orb(float t)=>null;            // Hold the moon out of its bucket.
            public virtual void Act(float t){}                      // Stamp extra actors and effects.
            public virtual void Grade(float t,ref Look look){}
            public virtual void Overlay(float t){}                  // Lettering, drawn after the grade. 1152 x 720 units; at 16:9 y runs from 36 to 684.
            public virtual bool Tree(ref Pose pose,string prop)=>true;    // Bend a tree or prop, or return false to clear it out of shot.
            protected static float Bar(float n)=>n*Reel.Bar/(float)Reel.Fps;
            protected static float Beat(float n)=>n*Reel.Beat/(float)Reel.Fps;
        }

        Take take;
        Take[] cutlist;
        readonly Play stage=new Play();
        protected float roll;                   // Camera roll for the renderer.
        protected Lens glass;
        protected Pond.Look look=Pond.Look.Plain;
        int rolled=-1;
        bool unseen;                            // True while stepping frames nobody will see or hear.
        V gaze;                                 // Lamps are chosen by distance from here.
        bool Live=>film==0||film==3;            // The night is really being played.
        protected bool Rolling=>film==3;
        protected bool Unseen=>unseen;
        protected bool cuesOnly;
        protected int TakeStart(int frame)=>TakeAt(frame).start;
        protected string TakeName(int frame)=>TakeAt(frame).id;
        Take TakeAt(int frame){foreach(var o in Cutlist)if(frame<o.start+o.length)return o;return Cutlist[Cutlist.Length-1];}
        Take[] Cutlist{get{
            if(cutlist!=null)return cutlist;
            var all=new List<Take>();int at=0;
            void Add(Take o,float bars){o.v=this;o.start=at;o.length=(int)Round(bars*Reel.Bar);at+=o.length;all.Add(o);}
            Schedule(Add);
            if(at!=Reel.Frames)throw new Exception("The cutlist runs "+at+" frames, not "+Reel.Frames);
            return cutlist=all.ToArray();
        }}
        // The whole edit, in bars.
        void Schedule(Action<Take,float> add){
            // I. The moon was getting smaller.
            add(new Lake(),5);add(new Hearth(),3);add(new Vow(),2);
            // II. So we stole it.
            add(new Snare(),2);add(new Haul_(),2);add(new Plunge_(),1);add(new Hush(),2);add(new Eyes(),1);
            // III. The forest wants it back.  (Frame 1800: the drop.)
            add(new March(),2);add(new Wickers(),1);add(new Descent(),3);add(new Vein(),1);add(new Hoist(),1);
            add(new Slings(),2);add(new Dive(),1);add(new Hazel(),2);
            // IV. We only meant to mend it.
            add(new Stump(),2);add(new Breach(),2);add(new Wards(),2);add(new Stand(),1);add(new Moonrise(),3);
            // Title and sting.
            add(new Title(),4.5f);add(new Sting(),2.5f);
        }

        // Advance to a frame. In order this is one step. Anywhere else it replays the take from its cut.
        public void Roll(int frame){
            var next=TakeAt(frame);
            if(next!=take || frame!=rolled+1){
                Clap(next);
                unseen=true;
                for(int i=-next.Preroll;i<frame-next.start;i++)Advance(i);
                unseen=false;
            }
            Advance(frame-next.start);rolled=frame;
        }
        void Clap(Take next){
            take=next;film=3;
            // Nothing survives a cut.
            active=null;moon=new Moon();cue=null;cinders.Clear();glow.Clear();
            Array.Clear(settled,0,settled.Length);Array.Clear(waited,0,waited.Length);
            Array.Clear(landing,0,2);Array.Clear(air,0,2);Array.Clear(tips,0,2);
            flare=draught=dance=stir=spin=tune=purr=crackle=0;probed=false;foundPages=0;indoors=scoping=false;
            toads.Clear();lastTime=0;lastResult=0;
            Set(-next.Preroll/(float)Reel.Fps);
            next.Build();stage.s=next.s;stage.me=0;
            if(!cuesOnly && next.s.g.seed!=seed)Landscape(next.s.g);
        }
        void Set(float t){clock=100+take.start/(float)Reel.Fps+t;outside=clock;}
        void Advance(int i){
            float t=i/(float)Reel.Fps;
            dt=1f/Reel.Fps;Set(t);
            take.Step(t);
            if(stage.s!=take.s)stage.s=take.s;
            Point(t,0,0);
            Events(take.s,Max(0,take.Pov),false);
            cue=take.Orb(t);Tide(take.s);
            // The cottage normally winds its toys and steps its sparks while drawing.
            // Run that clock even on a seek, collecting the moving shadow casters once.
            if(!cuesOnly){
                movers.Clear();
                if((eye-House.At).Len<27){
                    noting=true;Homestead(take.s);noting=false;casters.Clear();glow.Clear();
                    if(indoors)Array.Clear(settled,0,settled.Length);
                }
            }
        }
        // Aim for one sample of the current frame. Shift is in frames, 0 to 1. The offsets move the
        // eye across the lens, in units of its radius, while the plane of focus stays put.
        // Only the first sample of a frame may move time on.
        public void Sample(float shift,float u,float w,bool first){
            float t=(rolled-take.start+shift)/Reel.Fps;
            dt=0;probed=false;
            Set(t);cue=take.Orb(t);
            if(cue.HasValue){moon.p=cue.Value.p;moon.size=cue.Value.size;moon.phase=cue.Value.phase;}
            Point(t,u,w);
            look=Pond.Look.Plain;take.Grade(t,ref look);clarity=look.clarity;
            Shine();
        }
        void Point(float t,float u,float w){
            glass=new Lens{fov=45,focus=8};take.Shoot(t,ref glass);
            V ahead=(glass.target-glass.eye).Unit;
            var frame=Pose.At(glass.eye,ahead.Yaw,ahead.Pitch).Roll(glass.roll);
            V sharp=glass.eye+ahead*glass.focus;
            eye=glass.eye+frame.x*(u*glass.aperture)+frame.y*(w*glass.aperture);
            dir=(sharp-eye).Unit;roll=glass.roll;lens=glass.fov;
            camera=Pose.At(eye,dir.Yaw,dir.Pitch).Roll(roll);
            gaze=eye+dir*Min(12,glass.focus*.8f);
            indoors=House.Inside(eye);
        }
        protected V Upward=>camera.y;
        // The picture, without hands or HUD unless the take asks for them.
        public void Shot()=>Scene(stage);
        public void ShotShades()=>Shades(stage);
        public void ShotMirror()=>Reflect(stage);
        public void Lettering(){hudHeight=648;take.Overlay((rolled-take.start)/(float)Reel.Fps);}

        // ---- Camera moves, shared by every take. ----
        protected struct Mark {public float t,fov;public V eye,target;}
        static Mark At(float t,V eye,V target,float fov)=>new Mark{t=t,eye=eye,target=target,fov=fov};
        // A smooth path through every mark that comes to rest only at the ends, or not at all with glide.
        static void Track(float t,ref Lens lens,bool glide,params Mark[] m){
            int n=m.Length,i=0;while(i<n-2 && t>m[i+1].t)i++;
            float span=m[i+1].t-m[i].t,u=Sat((t-m[i].t)/span),a=u*u*(3-2*u),b=u*(1-u)*(1-u)*span,c=-u*u*(1-u)*span;
            float Slope(int k,Func<Mark,float> f)=>k==0||k==n-1?(glide?(f(m[k==0?1:n-1])-f(m[k==0?0:n-2]))/(m[k==0?1:n-1].t-m[k==0?0:n-2].t):0)
                :(f(m[k+1])-f(m[k-1]))/(m[k+1].t-m[k-1].t);
            float On(Func<Mark,float> f)=>f(m[i])*(1-a)+f(m[i+1])*a+Slope(i,f)*b+Slope(i+1,f)*c;
            lens.eye=P(On(o=>o.eye.x),On(o=>o.eye.y),On(o=>o.eye.z));
            lens.target=P(On(o=>o.target.x),On(o=>o.target.y),On(o=>o.target.z));
            lens.fov=On(o=>o.fov);
        }
        // An operator's breathing. Amount is in degrees.
        static void Hold(float t,ref Lens lens,float amount,int salt=0){
            V d=lens.target-lens.eye;float far=d.Len;
            lens.target=lens.eye+V.Aim(d.Yaw+amount*Waver(t*.7f,40+salt)+amount*.3f*Waver(t*2.1f,41+salt),
                d.Pitch+amount*.7f*Waver(t*.6f,42+salt)+amount*.25f*Waver(t*1.9f,43+salt))*far;
            lens.roll+=amount*.35f*Waver(t*.5f,44+salt);
        }
        // A blow, felt through the tripod and gone in a third of a second.
        static void Kick(float t,float at,ref Lens lens,float amount){
            float a=t-at;if(a<0||a>1)return;
            float k=amount*(float)Exp(-a*9);V d=lens.target-lens.eye;float far=d.Len;
            lens.target=lens.eye+V.Aim(d.Yaw+k*S(a*71),d.Pitch+k*C(a*83))*far;lens.roll+=k*.6f*S(a*59);
        }
    }
}
