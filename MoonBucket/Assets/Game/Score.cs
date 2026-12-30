using System;

namespace Pond
{
    // One persistent transport per piece. Keep the surface clock running on
    // trips underground so the player comes back to the right part of the fight.
    public enum Track { Lantern, Bramble, Knock, Thorns, Stump, Quartz, Rise, Spill, GroveAir, MineAir, Tide, Hold }

    public sealed class Score
    {
        public static readonly Track[] Tracks=(Track[])Enum.GetValues(typeof(Track));
        public static bool Loop(Track t)=>t!=Track.Rise && t!=Track.Spill;
        // The original score files are also sources for the beat-synced trailer.
        public static string File(Track t)=>(Air(t)?"score_":"score_night_")+t.ToString().ToLowerInvariant();
        static bool Air(Track t)=>t==Track.GroveAir || t==Track.MineAir;
        public static Track Surface(Night s){
            if(s==null)return Track.Lantern;
            if(s.result!=0)return s.result>0?Track.Rise:Track.Spill;
            // The first giant arrives at a different time on each seed.
            // Retain the finale after its death, even if the lane is clear.
            // Seed and round are shared by both players, including late joiners.
            // Replay the same layout to hear the other battle arrangements.
            bool heroic=(s.g.seed&1)!=(s.round&1);
            if(s.time>=s.g.firstStump)return heroic?Track.Hold:Track.Stump;
            if(s.time>=178)return heroic?Track.Tide:Track.Thorns;
            if(s.time<34 || (s.time>=153 && s.foes.Count==0))return Track.Bramble;
            return Track.Knock;
        }

        readonly float[] weight=new float[Tracks.Length];
        float duck,depth,focus=1,music=1;
        public bool MusicOff;
        public bool Celebrate;                 // The forest's ending is a party, not a lament.
        Night session;
        public void Duck(float seconds){duck=Math.Max(duck,seconds);}
        public delegate void Mix(Track track,float volume,float? startAt,bool stop);

        // A guest joining mid-wave should hear the same passage as the host.
        static float Offset(Track t,Night s){
            float elapsed=t==Track.Knock?s.time-34:
                (t==Track.Thorns || t==Track.Tide)?s.time-178:
                (t==Track.Stump || t==Track.Hold)?s.time-s.g.firstStump:0;
            return elapsed<.25f?0:elapsed;
        }

        static float Approach(float value,float target,float step)=>
            value<target?Math.Min(target,value+step):Math.Max(target,value-step);

        public void Update(Night s,int me,bool notes,float dt,Mix mix){
            Track theme=Celebrate?Track.Rise:Surface(s);
            if(session!=s){session=s;duck=0;}
            bool ending=!Loop(theme);
            float below=s==null || ending?0:Math.Min(1,Math.Max(0,(-s.players[me].pos.y-2)/8));
            depth=Approach(depth,below,dt*(ending?3:1));
            duck=Math.Max(0,duck-dt);
            focus=Approach(focus,ending?1:duck>0?.46f:notes?.62f:1,dt*(duck>0?6:1.2f));
            music=Approach(music,MusicOff?0:1,dt*4);
            foreach(Track t in Tracks){
                bool air=Air(t);
                bool cave=t==Track.Quartz || t==Track.MineAir;
                bool wanted=t==theme || (cave?depth>0:t==Track.GroveAir && depth<1);
                int i=(int)t;
                float old=weight[i];
                if(!wanted && old==0)continue;
                // Depth already interpolates on the lift. The endings enter
                // quickly enough to catch the first harp sweep or bassoon note.
                float fade=air || cave?.15f:ending?(wanted?.12f:.48f):1.6f;
                weight[i]=Approach(old,wanted?1:0,dt/fade);
                float level=air?(cave?.23f:.055f):music*focus*(Loop(t)?.45f:.62f);
                float local=cave?depth:Loop(t)?1-depth:1;
                float? startAt=old==0?Offset(t,s):(float?)null;
                mix(t,level*(float)Math.Sqrt(weight[i]*local),startAt,weight[i]==0);
            }
        }
    }
}
