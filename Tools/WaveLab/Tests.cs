using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Pond;

namespace WaveLab
{
    static class Tests
    {
        static void Check(bool ok,string why){if(!ok)throw new Exception("FAIL "+why);}
        static bool Same(Outcome a,Outcome b)=>a.damage==b.damage && a.time==b.time && a.end==b.end && a.leaks==b.leaks && a.shots==b.shots;

        public static void Run(List<int> techs,List<string> crews){
            Cuts();Shortcuts(crews);Mending(crews);Inert(techs,crews);Accuracy();
        }
        static void Cuts(){
            float gap=99;
            for(int seed=0;seed<2000;seed++){
                var night=Sim.Prepare(seed);
                for(int players=1;players<=2;players++){
                    float end=-99;int total=0;
                    foreach(var w in Shipped.All()){
                        var s=w.Roll(night,players,seed);
                        Check(s.knocks.Length>0,"empty wave");total+=s.knocks.Length;
                        gap=Math.Min(gap,s.start-end);end=s.start+s.knocks[s.knocks.Length-1].at;
                    }
                    Check(total==Shipped.Whole().Roll(night,players,seed).knocks.Length,"waves do not add up to the night");
                    Check(total==night.g.knocks.Count+(players==2?20:Night.soloRaids.Length),"spawns missing from the night");
                }
            }
            Check(gap>1,"a wave is cut in half: "+gap+"s between waves. Update Shipped.Cuts to match Grove.cs");
            Console.WriteLine("PASS the seven waves hold every spawn in the night, at least {0:0.0}s apart",gap);
        }
        // Whole nights with the game's own clock, spawner and forest must match the fast path.
        static void Shortcuts(List<string> crews){
            var o=new Options();var wave=Shipped.Whole();
            foreach(string crew in crews){
                const int n=48;var fast=new Outcome[n];var real=new Outcome[n];
                Parallel.For(0,n,i=>{
                    var c=new Setup{crew=crew,accuracy=.35f+.6f*(i%8)/7,tech=i%2==0?0:1<<2|1<<3,gates=i%3==0?"none":"all",ward=i%4==0?Setup.WhenHurt:Setup.NoWard,stone=i%5*4};
                    var bare=Sim.Prepare(i);var full=Sim.Prepare(i,true);
                    fast[i]=Sim.Run(bare,wave.Roll(bare,c.Players,i),c,o,i);
                    real[i]=Sim.Run(full,wave.Roll(full,c.Players,i),c,o,i,true);
                });
                int close=Enumerable.Range(0,n).Count(i=>fast[i].end==real[i].end && Math.Abs(fast[i].damage-real[i].damage)<2 && Math.Abs(fast[i].time-real[i].time)<1);
                double df=fast.Average(x=>x.damage),dr=real.Average(x=>x.damage),tf=fast.Average(x=>x.time),tr=real.Average(x=>x.time);
                Console.WriteLine("{0,-3} fast {1,5:0.0}% {2,5:0.0}s   real {3,5:0.0}% {4,5:0.0}s   {5} of {6} nights match",crew,df,tf,dr,tr,close,n);
                Check(Math.Abs(df-dr)<5 && Math.Abs(tf-tr)<8,"fast path drifts from the real night for "+crew);
            }
            Console.WriteLine("PASS shortcuts agree with full nights");
        }
        // Skipping quiet moments must not skip the repairs Warded Wicker makes in them.
        // Damage alone is too blunt to show that, so start with worn gates and compare the health regained.
        static void Mending(List<string> crews){
            var o=new Options();var wave=Shipped.Whole();
            foreach(string crew in crews){
                const int n=48;var fast=new Outcome[n];var real=new Outcome[n];
                Parallel.For(0,n,i=>{
                    var c=new Setup{crew=crew,accuracy=.6f+.4f*(i%8)/7,tech=1<<0|1<<1|1<<4|1<<13|(i%2==0?0:1<<5|1<<16),gates=i%3==0?"outer":"all",health=10,ward=i%4==0?Setup.WhenHurt:i%16*2};
                    var bare=Sim.Prepare(i);var full=Sim.Prepare(i,true);
                    fast[i]=Sim.Run(bare,wave.Roll(bare,c.Players,i),c,o,i);
                    real[i]=Sim.Run(full,wave.Roll(full,c.Players,i),c,o,i,true);
                });
                double f=fast.Average(x=>x.mended),r=real.Average(x=>x.mended);
                Console.WriteLine("{0,-3} fast mends {1,5:0.0}   real mends {2,5:0.0}",crew,f,r);
                Check(r>20 && Math.Abs(f-r)<.05*r,"fast path mends gates differently from the real night for "+crew);
            }
            Console.WriteLine("PASS gates mend as much with shortcuts as without");
        }
        static void Inert(List<int> techs,List<string> crews){
            var waves=Shipped.All();int compared=0;
            var o=new Options();
            Parallel.For(0,6000,i=>{
                var r=new Random(i);T Pick<T>(params T[] a)=>a[r.Next(a.Length)];
                var c=new Setup{crew=crews[r.Next(crews.Count)],tech=techs[r.Next(techs.Count)],accuracy=(float)r.NextDouble(),
                    gates=Pick("none","main","outer","inner","all"),stone=Pick(0,4,12),ward=Pick(Setup.NoWard,Setup.WhenHurt,5f)};
                var simple=c.Simplest(o);
                if(simple.Key==c.Key)return;
                System.Threading.Interlocked.Increment(ref compared);
                var night=Sim.Prepare(i);var script=waves[r.Next(waves.Count)].Roll(night,c.Players,i);
                Check(Same(Sim.Run(night,script,c,o,i),Sim.Run(night,script,simple,o,i)),"simplifying changed "+c.Key+" to "+simple.Key);
            });
            Console.WriteLine("PASS {0:N0} simplified situations play out identically",compared);
        }
        static void Accuracy(){
            var o=new Options();
            foreach(string crew in new[]{"t","w","tw"})foreach(float want in new[]{0f,.3f,.6f,.9f,1f}){
                long shots=0,hits=0;
                for(int i=0;i<150;i++){
                    var night=Sim.Prepare(i);var c=new Setup{crew=crew,accuracy=want};
                    var r=Sim.Run(night,Shipped.All()[i%7].Roll(night,c.Players,i),c,o,i);
                    shots+=r.shots;hits+=r.hits;
                }
                double got=(double)hits/shots;
                // Two witches sometimes fire on the same step and the second finds the spirit already gone.
                double wasted=crew.Length==2?.005:0;
                Check(shots>500 && Math.Abs(got-want)<4.5*Math.Sqrt(want*(1-want)/shots)+wasted+1e-9,"asked for "+want+" accuracy, got "+got);
            }
            Console.WriteLine("PASS shots land at the requested accuracy");
        }
    }
}
