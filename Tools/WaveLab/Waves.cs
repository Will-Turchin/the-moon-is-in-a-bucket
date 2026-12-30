using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Pond;

namespace WaveLab
{
    public struct Knock { public float at; public int id,lane,kind; }

    // One wave rolled for one seed. Times count from the first spawn.
    public class Script
    {
        public readonly Knock[] knocks;
        public readonly float start;       // Night time of the first spawn, for shipped waves.
        public readonly int main;          // The lane most of the wave uses.
        public Script(IEnumerable<Knock> source){
            knocks=source.OrderBy(k=>k.at).ToArray();
            if(knocks.Length==0)return;
            start=knocks[0].at;
            for(int i=0;i<knocks.Length;i++)knocks[i].at-=start;
            main=knocks.Count(k=>k.lane==1)*2>knocks.Length?1:0;
        }
    }

    public abstract class Wave
    {
        public string name;
        public abstract Script Roll(Night night,int players,int seed);
    }

    // A slice of the real night, read from the generator the game uses. Nothing is copied here
    // except where one wave stops and the next begins. --test checks those cuts fall in lulls.
    public class Shipped : Wave
    {
        public static readonly float[] Cuts={0,80,111,139.5f,180,230,260,1000};
        static readonly string[] names={"1 First knock","2 High root","3 Acorn rush","4 Ambush","5 Second watch","6 Crossing","7 Swarm"};
        public float from,to;
        public static List<Wave> All()=>names.Select((n,i)=>(Wave)new Shipped{name=n,from=Cuts[i],to=Cuts[i+1]}).ToList();
        public static Wave Whole()=>new Shipped{name="Whole night",from=0,to=1000};
        public override Script Roll(Night night,int players,int seed){
            var list=new List<Knock>();
            for(int i=0;i<night.g.knocks.Count;i++){
                var k=night.g.knocks[i];
                list.Add(new Knock{at=k.at,lane=k.lane,kind=k.kind,id=i+1});
            }
            list.AddRange(Raids(night,players));
            return new Script(list.Where(k=>k.at>=from && k.at<to));
        }
        // Raids live inside Night, so play an empty night and write down who turns up.
        static readonly Knock[][] raids=new Knock[4][];
        static Knock[] Raids(Night night,int players){
            int first=night.g.first+2*(players-1);
            if(raids[first]!=null)return raids[first];
            var s=Sim.Clone(night);var found=new List<Knock>();
            if(players==2)s.Join();
            s.next=s.g.knocks.Count;
            for(int t=0;t<(int)Night.Finish;t++){
                s.Tick(default,default,1);
                foreach(var f in s.foes)if(!f.summoned)found.Add(new Knock{at=s.time,id=f.id,lane=f.lane,kind=f.kind});
                s.foes.Clear();
            }
            return raids[first]=found.ToArray();
        }
    }

    // A wave written in a text file. Each line mirrors a Pack(...) call in Grove.cs.
    public class Custom : Wave
    {
        class Line {
            public int kind,count=1,only;
            public float at,every=1,jitter=1.4f,stray;
            public string lane="main";
            public bool caps;
        }
        static readonly string[] kinds={"acorn","toadstool","stump","witch","bird"};
        static readonly string[] lanes={"main","other","root","west","east","any"};
        readonly List<Line> lines=new List<Line>();
        public Custom(string path){
            name=Path.GetFileNameWithoutExtension(path);
            int row=0;
            foreach(string raw in File.ReadAllLines(path)){
                row++;
                string text=raw.Split('#')[0].Trim();
                if(text=="")continue;
                if(text.StartsWith("name ")){name=text.Substring(5).Trim();continue;}
                try{lines.Add(Parse(text));}
                catch(Exception e){throw new Exception(path+" line "+row+": "+e.Message);}
            }
            if(lines.Count==0)throw new Exception(path+" has no spawns");
            foreach(int solo in new[]{1,2})
                if(lines.All(l=>l.only!=0 && l.only!=solo))throw new Exception(path+" is empty for "+solo+" player(s)");
        }
        static Line Parse(string text){
            var words=text.Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
            var l=new Line{kind=Array.IndexOf(kinds,words[0])};
            if(l.kind<0)throw new Exception("unknown spirit '"+words[0]+"'. Use "+string.Join(", ",kinds));
            l.stray=l.kind==0?.2f:0;
            foreach(string word in words.Skip(1)){
                if(word=="caps"){l.caps=true;continue;}
                if(word=="solo"){l.only=1;continue;}
                if(word=="coop"){l.only=2;continue;}
                var pair=word.Split('=');
                if(pair.Length!=2)throw new Exception("expected key=value, got '"+word+"'");
                if(pair[0]=="lane"){
                    if(Array.IndexOf(lanes,pair[1])<0)throw new Exception("unknown lane '"+pair[1]+"'. Use "+string.Join(", ",lanes));
                    l.lane=pair[1];continue;
                }
                if(!float.TryParse(pair[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float v) || !(v>=0 && v<=100000))
                    throw new Exception("'"+word+"' needs a number of zero or more");
                switch(pair[0]){
                    case "at":l.at=v;break;
                    case "count":
                        if(v<1 || v>1000 || v!=(int)v)throw new Exception("count must be a whole number from 1 to 1000");
                        l.count=(int)v;break;
                    case "every":l.every=v;break;
                    case "jitter":l.jitter=v;break;
                    case "stray":l.stray=v;break;
                    default:throw new Exception("unknown setting '"+pair[0]+"'. Use at, count, every, jitter, stray or lane");
                }
            }
            return l;
        }
        public override Script Roll(Night night,int players,int seed){
            var r=new Random(seed^0x3a7e);var list=new List<Knock>();
            int main=r.Next(2),root=night.g.root;
            foreach(var l in lines)for(int i=0;i<l.count;i++){
                // Roll before filtering, so solo and co-op see the same shared spawns.
                float late=(float)r.NextDouble()*l.jitter;
                bool stray=r.NextDouble()<l.stray;int any=r.Next(2);
                if(l.only!=0 && l.only!=players)continue;
                bool cap=l.caps && i%4==2;
                int lane=l.lane=="main"?main:l.lane=="other"?1-main:l.lane=="root"?root:l.lane=="west"?0:l.lane=="east"?1:any;
                list.Add(new Knock{at=l.at+i*l.every+late,id=list.Count+1,kind=cap?Pest.Toadstool:l.kind,lane=cap?root:stray?1-lane:lane});
            }
            return new Script(list);
        }
    }
}
