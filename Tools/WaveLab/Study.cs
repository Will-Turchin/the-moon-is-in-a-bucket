using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Pond;

namespace WaveLab
{
    // What every upgrade does, measured where it has a chance to matter.
    // Each comparison plays the same seeds with and without one upgrade.
    class Study
    {
        const int Homing=Night.Homing;
        static int Bit(int i)=>1<<i;
        static int All=>(1<<Night.TechNames.Length)-1;
        public static int Closure(int i){
            int mask=Bit(i);
            foreach(int n in new[]{Night.TechNeeds[i],Night.TechCrossA[i],Night.TechCrossB[i]})if(n>=0)mask|=Closure(n);
            return mask;
        }
        public static int Cost(int set)=>Enumerable.Range(0,Night.TechCosts.Length).Where(i=>(set&Bit(i))!=0).Sum(i=>Night.TechCosts[i]);
        // The richest kit that could still lack this upgrade: everything except what builds on it.
        static int Late(int i){int set=All;for(int j=0;j<Night.TechNames.Length;j++)if((Closure(j)&Bit(i))!=0)set&=~Bit(j);return set;}

        struct Pairing { public double mean,margin; }
        static Pairing Compare(IEnumerable<double> gains){
            var g=gains.ToArray();double m=g.Average();
            return new Pairing{mean=m,margin=g.Length<2?0:1.96*Math.Sqrt(g.Sum(x=>(x-m)*(x-m))/(g.Length-1)/g.Length)};
        }

        public static void Run(string output,int fighting,Options world,int threads,int rounds,HashSet<string> parts){
            Directory.CreateDirectory(output);
            var po=new ParallelOptions{MaxDegreeOfParallelism=threads};
            if(parts.Contains("fights"))Fights(output,fighting,world,po,rounds);
            if(parts.Contains("refunds"))Refunds(output,fighting,world,po,rounds);
            if(parts.Contains("mining"))Mining(output,po,Math.Max(8,rounds/4));       // Income barely varies between seeds.
        }

        static void Fights(string output,int fighting,Options world,ParallelOptions po,int rounds){
            var waves=Shipped.All();
            var crews=new[]{"t","w","a","tt","tw","ta","ww","wa","aa"};
            var accuracies=new[]{.2f,.4f,.6f,.8f,1f};
            var techs=Enumerable.Range(0,Night.TechNames.Length).Where(i=>(fighting&Bit(i))!=0).ToArray();
            var cells=new Dictionary<string,int>();var jobs=new List<(int wave,Setup setup)>();
            int Cell(int wave,string crew,float a,int tech){
                var c=new Setup{crew=crew,accuracy=a,tech=tech&fighting,gates="outer",stone=8,ward=Setup.WhenHurt}.Simplest(world);
                string key=wave+"|"+c.Key;
                if(!cells.TryGetValue(key,out int at)){cells[key]=at=jobs.Count;jobs.Add((wave,c));}
                return at;
            }
            var asks=new List<(int tech,string when,string crew,int wave,int[] without,int[] with)>();
            foreach(int t in techs)foreach(string when in new[]{"early","late"})foreach(string crew in crews)for(int w=0;w<waves.Count;w++){
                int with=when=="early"?Closure(t):Late(t)|Bit(t),none=with&~Bit(t);int ww=w;string cc=crew;
                asks.Add((t,when,crew,w,accuracies.Select(a=>Cell(ww,cc,a,none)).ToArray(),accuracies.Select(a=>Cell(ww,cc,a,with)).ToArray()));
            }
            var damage=new float[jobs.Count,rounds];
            Parallel.For(0,rounds,po,r=>{
                var night=Sim.Prepare(r+1);
                var scripts=new Script[waves.Count,3];
                for(int i=0;i<jobs.Count;i++){
                    var (w,c)=jobs[i];
                    var script=scripts[w,c.Players]??(scripts[w,c.Players]=waves[w].Roll(night,c.Players,r+1));
                    damage[i,r]=Sim.Run(night,script,c,world,r+1).damage;
                }
            });
            using(var f=new StreamWriter(Path.Combine(output,"upgrade-fights.csv"))){
                f.WriteLine("upgrade,cost,cost_with_needs,bought,crew,wave,applies,damage_without,damage_saved,margin95,best_accuracy,best_saved,best_margin95");
                foreach(var q in asks){
                    var total=Compare(Enumerable.Range(0,rounds).Select(r=>Enumerable.Range(0,accuracies.Length).Average(a=>(double)damage[q.without[a],r]-damage[q.with[a],r])));
                    var each=Enumerable.Range(0,accuracies.Length).Select(a=>Compare(Enumerable.Range(0,rounds).Select(r=>(double)damage[q.without[a],r]-damage[q.with[a],r]))).ToArray();
                    int b=Array.IndexOf(each,each.OrderByDescending(e=>e.mean).First());
                    double before=q.without.Average(i=>Enumerable.Range(0,rounds).Average(r=>(double)damage[i,r]));
                    f.WriteLine(string.Join(",",Night.TechNames[q.tech],Night.TechCosts[q.tech],Cost(Closure(q.tech)),q.when,q.crew,waves[q.wave].name,
                        q.without.SequenceEqual(q.with)?"no":"yes",N(before),N(total.mean),N(total.margin),N(accuracies[b]*100),N(each[b].mean),N(each[b].margin)));
                }
            }
            Console.WriteLine("Fights: {0:N0} situations x {1} seeds",jobs.Count,rounds);
        }

        // Deep Store pays in stone, which damage understates. Whole nights, because one wave breaks few gates.
        static void Refunds(string output,int fighting,Options world,ParallelOptions po,int rounds){
            const int Store=14;
            var night=Shipped.Whole();
            var kits=new[]{("outer",0),("outer",8),("all",8),("all",40)};
            var rows=new List<(string when,Setup without,Setup with)>();
            foreach(string when in new[]{"early","late"})foreach(string crew in new[]{"w","tw","ww","wa"})
            foreach(float aim in new[]{.4f,.6f,.8f})foreach(var (gates,stone) in kits){
                int with=when=="early"?Closure(Store):Late(Store)|Bit(Store);
                Setup Kit(int tech)=>new Setup{crew=crew,accuracy=aim,tech=tech&fighting,gates=gates,stone=stone,ward=Setup.WhenHurt}.Simplest(world);
                rows.Add((when,Kit(with&~Bit(Store)),Kit(with)));
            }
            var runs=new Outcome[rows.Count,2,rounds];
            Parallel.For(0,rounds,po,r=>{
                var bare=Sim.Prepare(r+1);
                var scripts=new[]{null,night.Roll(bare,1,r+1),night.Roll(bare,2,r+1)};
                for(int i=0;i<rows.Count;i++)for(int k=0;k<2;k++){
                    var c=k==0?rows[i].without:rows[i].with;
                    runs[i,k,r]=Sim.Run(bare,scripts[c.Players],c,world,r+1);
                }
            });
            using(var f=new StreamWriter(Path.Combine(output,"upgrade-refunds.csv"))){
                f.WriteLine("bought,crew,accuracy,gates,spare_stone,broken_without,broken_with,stone_returned,margin95,nights_5_broken,least_returned_then,damage_without,damage_saved,damage_margin95");
                for(int i=0;i<rows.Count;i++){
                    var c=rows[i].with;
                    var a=Enumerable.Range(0,rounds).Select(r=>runs[i,0,r]).ToArray();var b=Enumerable.Range(0,rounds).Select(r=>runs[i,1,r]).ToArray();
                    var paid=Compare(b.Select(x=>(double)x.refunded));var saved=Compare(a.Zip(b,(x,y)=>(double)x.damage-y.damage));
                    var rough=b.Where(x=>x.broken>=5).ToArray();
                    f.WriteLine(string.Join(",",rows[i].when,c.crew,N(c.accuracy*100),c.gates,c.stone,N(a.Average(x=>x.broken)),N(b.Average(x=>x.broken)),N(paid.mean),N(paid.margin),
                        rough.Length,rough.Length==0?"":N(rough.Min(x=>x.refunded)),N(a.Average(x=>x.damage)),N(saved.mean),N(saved.margin)));
                }
            }
            Console.WriteLine("Refunds: {0} whole nights x {1} seeds",rows.Count*2,rounds);
        }

        static void Mining(string output,ParallelOptions po,int rounds){
            float[] spans={60,120,200,300};
            var modes=new[]{("solo",false,false),("pair",true,false),("pair + winch",true,true)};
            var techs=Enumerable.Range(0,Night.TechNames.Length).ToArray();
            foreach(var (kit,tech) in new[]{("nothing",0),("Tempered Pick",Bit(8))}){
                var fetch=new double[rounds];
                Parallel.For(0,rounds,po,r=>fetch[r]=Miner.Fetch(Sim.Prepare(r+1),tech));
                Console.WriteLine("Turnip with {0}: {1:0.0}s from the lift and back, {2:0.0} to {3:0.0}",kit,fetch.Average(),fetch.Min(),fetch.Max());
            }
            using(var f=new StreamWriter(Path.Combine(output,"upgrade-mining.csv"))){
                f.WriteLine("upgrade,cost,cost_with_needs,bought,mode,seconds,stone_without,stone_with,gained,margin95,gems_per_min,lift_moving_pct,mine_empty_at,ward_up_pct");
                // Only these reach the mine. The rest are left out so the same digging is not repeated.
                int mine=Bit(6)|Bit(7)|Bit(8)|Bit(9)|Bit(10)|Bit(11)|Bit(16)|Bit(17)|Bit(Homing);
                int Useful(int set)=>set&mine;
                var sets=techs.SelectMany(t=>new[]{Closure(t),Closure(t)&~Bit(t),Late(t),Late(t)|Bit(t)}).Select(Useful).Distinct().ToArray();
                foreach(var (mode,pair,crank) in modes){
                    var digs=new Haul[sets.Length,Miner.Plans.Length*3,rounds][];
                    Parallel.For(0,rounds,po,r=>{
                        var night=Sim.Prepare(r+1);
                        for(int i=0;i<sets.Length;i++)for(int plan=0;plan<Miner.Plans.Length;plan++){
                            int deepest=Miner.Plans[plan].Max(Math.Abs);
                            if(deepest>=2 && (sets[i]&Bit(8))==0 || deepest==3 && (sets[i]&Bit(17))==0)continue;
                            for(int habit=0;habit<Miner.Habits(sets[i]);habit++)
                                digs[i,plan*3+habit,r]=Miner.Dig(night,sets[i],pair,crank,Miner.Plans[plan],habit,spans);
                        }
                    });
                    for(int k=0;k<spans.Length;k++){
                    float span=spans[k];
                    var hauls=new Dictionary<int,Haul[]>();var floors=new Dictionary<int,int>();
                    // A sensible miner knows which order of floors, and which way of using Quick Bank, pays best with their kit. Pick it by average, not by luck per seed.
                    for(int i=0;i<sets.Length;i++){
                        double most=-1;
                        for(int plan=0;plan<Miner.Plans.Length*3;plan++){
                            if(digs[i,plan,0]==null)continue;
                            var h=Enumerable.Range(0,rounds).Select(r=>digs[i,plan,r][k]).ToArray();
                            double mean=h.Average(x=>x.stone);
                            if(mean>most){most=mean;hauls[sets[i]]=h;floors[sets[i]]=plan;}
                        }
                    }
                    foreach(int t in techs.Where(t=>(mine&Bit(t))!=0))foreach(string when in new[]{"early","late"}){
                        int with=when=="early"?Closure(t):Late(t)|Bit(t);
                        var a=hauls[Useful(with&~Bit(t))];var b=hauls[Useful(with)];
                        var d=Compare(a.Zip(b,(x,y)=>(double)y.stone-x.stone));
                        f.WriteLine(string.Join(",",Night.TechNames[t],Night.TechCosts[t],Cost(Closure(t)),when,mode,span,N(a.Average(x=>x.stone)),N(b.Average(x=>x.stone)),
                            N(d.mean),N(d.margin),N(b.Average(x=>x.gems)/span*60),N(b.Average(x=>x.moving)*100),N(b.Average(x=>x.dry)),N(b.Average(x=>x.warded)*100)));
                    }
                    var bare=hauls[0];
                    Console.WriteLine("Mining {0,-13}{1,4:0}s: {2,5:0.0} stone with nothing, {3,5:0.0} with everything, floors {4}",mode,span,bare.Average(x=>x.stone),
                        hauls[Useful(All)].Average(x=>x.stone),string.Join(" ",Miner.Plans[floors[Useful(All)]/3]));
                    }
                }
            }
        }
        static string N(double v)=>Math.Round(v,2).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
