using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Pond;

namespace WaveLab
{
    // Running totals for one situation. Keeps a histogram, so no trial has to be stored.
    class Cell
    {
        public Wave wave;public Setup setup;
        public int n,lost,stalled,cleared;
        double d,dd,t,tt,clear,leaks;
        readonly int[] bins=new int[101];
        public void Add(Outcome o){
            n++;d+=o.damage;dd+=o.damage*o.damage;t+=o.time;tt+=(double)o.time*o.time;leaks+=o.leaks;
            bins[Math.Max(0,Math.Min(100,(int)Math.Round(o.damage)))]++;
            if(o.end<0)lost++;else if(o.end==0)stalled++;else{cleared++;clear+=o.time;}
        }
        public double Damage=>d/n;
        public double Time=>t/n;
        public double Leaks=>leaks/n;
        public double Clear=>cleared>0?clear/cleared:-1;
        // 95% margins. Two imagined trials, one untouched and one lost, stop a run of
        // identical results from claiming perfect certainty.
        public double DamageMargin{get{double m=(d+100)/(n+2);return 1.96*Math.Sqrt(((dd+10000)/(n+2)-m*m)/n);}}
        public double TimeMargin=>1.96*Math.Sqrt(Math.Max(0,tt/n-Time*Time)/n);
        public int Percentile(double p){
            int sum=0;for(int i=0;i<=100;i++){sum+=bins[i];if(sum>=p*n)return i;}
            return 100;
        }
        // Wilson interval for the chance of losing the bucket.
        public (double low,double high) LostRange(){
            const double z=1.96;double p=(double)lost/n,mid=(p+z*z/(2*n))/(1+z*z/n);
            double half=z/(1+z*z/n)*Math.Sqrt(p*(1-p)/n+z*z/(4.0*n*n));
            return (Math.Max(0,mid-half)*100,Math.Min(1,mid+half)*100);
        }
        public bool Settled(double precision,int least)=>n>=least && DamageMargin<=precision && TimeMargin<=precision*Math.Max(.5,Time*.015);
    }

    // Summary of one accuracy curve.
    struct Curve { public double par,skill;public string verdict; }

    class Lab
    {
        // Research that changes a fight, and short names for it. Everything else only helps the miner.
        static readonly int[] fighting={0,1,2,3,4,5,12,13,14,15,16};
        static readonly string[] nick={"wicker","posts","arc","quick","ward","vessel","bench","warded","store","alarm","moonsteel"};
        static readonly CultureInfo I=CultureInfo.InvariantCulture;

        readonly Options world=new Options();
        List<Wave> waves=Shipped.All();
        List<string> crews=Crews("all"),gates=new List<string>{"outer"};
        List<float> accuracy=Numbers("10:100:10"),wards=new List<float>{Setup.NoWard};
        List<int> techs=Techs("none,full"),stones=new List<int>{0};
        double precision=2,low=5,high=25;float reference=.6f;
        int least=128,most=4000,studyRounds=64,seed=1,threads=Environment.ProcessorCount;
        HashSet<string> parts=new HashSet<string>{"fights","refunds","mining"};
        string output="Tools/WaveLab/out";
        bool open,study;

        static List<string> Crews(string text){
            var solo=new[]{"t","w","a"};var pair=new[]{"tt","tw","ta","ww","wa","aa"};
            var list=new List<string>();
            foreach(string s in text.Split(','))
                if(s=="all"){list.AddRange(solo);list.AddRange(pair);}
                else if(s=="solo")list.AddRange(solo);
                else if(s=="coop")list.AddRange(pair);
                else{
                    // "wt" and "tw" are the same team.
                    string c=new string(s.OrderBy(x=>"twa".IndexOf(x)).ToArray());
                    if(!solo.Contains(c) && !pair.Contains(c))throw new Exception("unknown crew '"+s+"'. Use t, w or a for each witch, or solo, coop, all");
                    list.Add(c);
                }
            return list.Distinct().ToList();
        }
        static float Number(string s,double min,double max){
            if(!float.TryParse(s,NumberStyles.Float,I,out float v) || !(v>=min && v<=max))throw new Exception("'"+s+"' should be a number from "+min+" to "+max);
            return v;
        }
        static List<float> Numbers(string text){
            var list=new List<float>();
            foreach(string s in text.Split(',')){
                var r=s.Split(':');
                if(r.Length==1)list.Add(Number(s,0,100)/100);
                else if(r.Length==3){
                    float a=Number(r[0],0,100),b=Number(r[1],a,100),step=Number(r[2],.1,100);
                    for(int i=0;a+i*step<=b+.001f;i++)list.Add((a+i*step)/100);
                }else throw new Exception("accuracy looks like 60, 40,60,80 or 10:100:10");
            }
            return list.Distinct().OrderBy(a=>a).ToList();
        }
        static int Bit(int i)=>1<<i;
        // Everything a tech needs before it can be bought.
        static int Closure(int i){
            int mask=Bit(i);
            foreach(int need in new[]{Night.TechNeeds[i],Night.TechCrossA[i],Night.TechCrossB[i]})if(need>=0)mask|=Closure(need);
            return mask;
        }
        static readonly int fight=fighting.Sum(i=>Bit(i));
        static int Need(int i)=>Closure(i)&fight;
        static List<int> Techs(string text){
            var list=new List<int>();
            foreach(string s in text.Split(','))
                if(s=="none")list.Add(0);
                else if(s=="full")list.Add(fight);
                else if(s=="each"){list.Add(0);list.AddRange(fighting.Select(Need));}
                else if(s=="all"){
                    // Every set a player could own. Economy research needed along the way is assumed bought.
                    for(int m=0;m<1<<fighting.Length;m++){
                        int set=0;for(int i=0;i<fighting.Length;i++)if((m>>i&1)!=0)set|=Bit(fighting[i]);
                        if(fighting.All(i=>(set&Bit(i))==0 || (Need(i)&~set)==0))list.Add(set);
                    }
                }else{
                    int set=0;
                    foreach(string word in s.Split('+')){
                        int i=Array.IndexOf(nick,word);
                        if(i<0)throw new Exception("unknown research '"+word+"'. Use none, full, each, all or "+string.Join(", ",nick)+" joined with +");
                        set|=Need(fighting[i]);
                    }
                    list.Add(set);
                }
            return list.Distinct().ToList();
        }
        static string TechName(int set)=>set==0?"none":set==fight?"full":string.Join("+",fighting.Select((t,i)=>(set&Bit(t))!=0?nick[i]:null).Where(n=>n!=null));
        static string WardName(float w)=>w==Setup.NoWard?"none":w==Setup.WhenHurt?"hurt":w.ToString("0.#",I)+"s";
        static List<float> Wards(string text)=>text.Split(',').Select(s=>s=="none"?Setup.NoWard:s=="hurt"?Setup.WhenHurt:Number(s.TrimEnd('s'),0,1000)).Distinct().ToList();
        static List<Wave> Waves(string text){
            var list=new List<Wave>();var all=Shipped.All();
            foreach(string s in text.Split(',')){
                if(s=="all")list.AddRange(all);
                else if(s=="night")list.Add(Shipped.Whole());
                else if(int.TryParse(s,out int n) && n>=1 && n<=all.Count)list.Add(all[n-1]);
                else if(File.Exists(s))list.Add(new Custom(s));
                else if(Directory.Exists(s))list.AddRange(Directory.GetFiles(s,"*.wave").OrderBy(f=>f).Select(f=>new Custom(f)));
                else throw new Exception("no wave '"+s+"'. Use 1 to "+all.Count+", all, night, a .wave file or a folder of them");
            }
            if(list.Count==0)throw new Exception("no waves found in "+text);
            // Reports tell waves apart by name.
            foreach(var twins in list.GroupBy(w=>w.name).Where(g=>g.Count()>1)){int i=1;foreach(var w in twins)if(i++>1)w.name+=" ("+(i-1)+")";}
            return list;
        }

        const string Help=@"WaveLab plays waves with simulated witches and measures how hard they are.

  WaveLab.cmd [options]

What to test. Comma lists are combined in every way.
  --waves     1 to 7, all, night, a .wave file or a folder      (all)
  --crew      one letter per witch: t turret, w wand, a away.
              Free slings fire by themselves. Or solo, coop, all (all)
  --accuracy  percent, as 60 or 40,60 or 10:100:10              (10:100:10)
  --tech      none, full, each, all, or names joined with +     (none,full)
              wicker posts arc quick ward vessel bench warded store alarm moonsteel
  --gates     none, main, outer, inner, all                     (outer)
  --stone     spare stone. Wand witches rebuild gates with it   (0)
  --ward      none, hurt (first damage), or seconds into wave   (none)

How to judge it
  --target    accuracy:low-high, the damage you want there      (60:5-25)

How to run it
  --precision stop once damage is known to +/- this many points (2)
              and time to a matching margin, 3% or 1 second at 2. Try 5 for wide sweeps
  --trials    least-most rounds for each situation              (128-4000)
  --lift      percent of time the lift moves while mining       (45)
  --gem       seconds between gems while mining                 (8)
  --seed      first seed                                        (1)
  --threads   worker threads                                    (all cores)
  --out       folder for report.html, results.csv, upgrades.csv (Tools/WaveLab/out)
  --open      open the report when finished
  --upgrades  measure what each upgrade is worth in fights and in the mine
  --only      with --upgrades, just fights, refunds or mining    (all)
  --test      check the simulator against the real game rules
";
        static int Main(string[] args){
            CultureInfo.DefaultThreadCurrentCulture=CultureInfo.CurrentCulture=I;
            try{
                if(args.Any(a=>a=="--help" || a=="-h" || a=="/?")){Console.Write(Help);return 0;}
                if(args.Contains("--test")){Tests.Run(Techs("all"),Crews("all"));return 0;}
                var lab=new Lab();lab.Read(args);
                if(lab.study)Study.Run(lab.output,fight,lab.world,lab.threads,lab.studyRounds,lab.parts);else lab.Go();
                return 0;
            }catch(Exception e){
                if(e is AggregateException many)e=many.Flatten().InnerExceptions[0];
                Console.Error.WriteLine("WaveLab: "+e.Message);
                if(Environment.GetEnvironmentVariable("WAVELAB_TRACE")!=null)Console.Error.WriteLine(e);
                return 1;
            }
        }
        void Read(string[] args){
            for(int i=0;i<args.Length;i++){
                string key=args[i];
                if(key=="--open"){open=true;continue;}
                if(key=="--upgrades"){study=true;continue;}
                if(!key.StartsWith("--") || i+1>=args.Length)throw new Exception("unexpected '"+key+"'. Try --help");
                string v=args[++i];
                switch(key){
                    case "--only":
                        parts=new HashSet<string>(v.Split(','));
                        if(!parts.IsSubsetOf(new[]{"fights","refunds","mining"}))throw new Exception("--only takes fights, refunds and mining");
                        break;
                    case "--waves":waves=Waves(v);break;
                    case "--crew":crews=Crews(v);break;
                    case "--accuracy":accuracy=Numbers(v);break;
                    case "--tech":techs=Techs(v);break;
                    case "--gates":gates=v.Split(',').Distinct().ToList();foreach(string g in gates)Sim.Gates(g,0);break;
                    case "--stone":stones=v.Split(',').Select(s=>(int)Number(s,0,999)).Distinct().ToList();break;
                    case "--ward":wards=Wards(v);break;
                    case "--target":{
                        var p=v.Split(':','-');
                        if(p.Length!=3)throw new Exception("--target looks like 60:5-25");
                        reference=Number(p[0],0,100)/100;low=Number(p[1],0,100);high=Number(p[2],low,100);break;
                    }
                    case "--precision":precision=Number(v,.1,50);break;
                    case "--trials":{
                        var p=v.Split('-');
                        least=studyRounds=(int)Number(p[0],2,1e6);most=p.Length>1?(int)Number(p[1],least,1e6):least;break;
                    }
                    case "--lift":world.lift=Number(v,0,100)/100;break;
                    case "--gem":world.gem=Number(v,.5,1000);break;
                    case "--seed":seed=(int)Number(v,0,1e6);break;
                    case "--threads":threads=(int)Number(v,1,256);break;
                    case "--out":output=v;break;
                    default:throw new Exception("unknown option "+key+". Try --help");
                }
            }
            // The target is read off the curve, so its accuracy has to be on it.
            if(!accuracy.Any(a=>Math.Abs(a-reference)<.0005f)){accuracy.Add(reference);accuracy.Sort();}
            reference=accuracy.First(a=>Math.Abs(a-reference)<.0005f);
        }

        IEnumerable<Setup> Scenarios(){
            foreach(string crew in crews)foreach(int tech in techs)foreach(string gate in gates)
            foreach(int stone in stones)foreach(float ward in wards)
                yield return new Setup{crew=crew,tech=tech,gates=gate,stone=stone,ward=ward};
        }

        // Every situation meets the same seeds, so differences between them are not down to luck.
        // A round of seeds runs in parallel, then settled situations drop out.
        void Simulate(List<Cell> cells){
            const int round=64;
            var active=cells;int done=0;long trials=0;
            var watch=Stopwatch.StartNew();var shown=-5000L;
            while(active.Count>0){
                int size=Math.Min(round,most-done),width=active.Count;
                var results=new Outcome[width*size];
                var byWave=active.Select((c,i)=>(c,i)).GroupBy(x=>(x.c.wave,x.c.setup.Players)).ToArray();
                int from=seed+done;
                Parallel.For(0,size,new ParallelOptions{MaxDegreeOfParallelism=threads},t=>{
                    var night=Sim.Prepare(from+t);
                    foreach(var group in byWave){
                        var script=group.Key.wave.Roll(night,group.Key.Players,from+t);
                        foreach(var (cell,i) in group)results[i*size+t]=Sim.Run(night,script,cell.setup,world,from+t);
                    }
                });
                // Added in order, so the thread count never changes the answer.
                for(int i=0;i<width;i++)for(int t=0;t<size;t++)active[i].Add(results[i*size+t]);
                done+=size;trials+=results.Length;
                active=done>=most?new List<Cell>():active.Where(c=>!c.Settled(precision,least)).ToList();
                if(watch.ElapsedMilliseconds-shown>3000){
                    shown=watch.ElapsedMilliseconds;
                    Console.Error.WriteLine("  {0:0}s  {1:N0} rounds played, {2:N0} of {3:N0} situations still settling",shown/1000.0,trials,active.Count,cells.Count);
                }
            }
            double s=watch.Elapsed.TotalSeconds;
            Console.WriteLine("{0:N0} rounds in {1:0.0}s ({2:N0} per second)",trials,s,trials/s);
            int loose=cells.Count(c=>!c.Settled(precision,least));
            if(loose>0)Console.WriteLine("{0:N0} situations reached {1:N0} rounds before settling. Their margins are wider than asked. Raise --trials.",loose,most);
        }

        Curve Judge(Cell[] line){
            int at=accuracy.IndexOf(reference);
            double hurt=line[at].Damage;
            // The lowest accuracy that keeps damage inside the target from there on up.
            int k=line.Length;while(k>0 && line[k-1].Damage<=high)k--;
            double par=k==line.Length?-1:accuracy[k]*100;
            if(k>0 && k<line.Length){
                double a=line[k-1].Damage,b=line[k].Damage;
                par=100*(accuracy[k-1]+(accuracy[k]-accuracy[k-1])*(a-high)/(a-b));
            }
            return new Curve{par=par,skill=line[0].Damage-line[line.Length-1].Damage,
                verdict=hurt<low?"too easy":hurt>high?"too hard":"on target"};
        }

        struct Gain { public Wave wave;public Setup setup;public int tech,pairs;public double damage,lost,time,best;public string why; }
        // What each upgrade is worth, averaged over every set that can take it.
        List<Gain> Upgrades(Dictionary<(Wave,string),Cell> found){
            var gains=new List<Gain>();var have=new HashSet<int>(techs);
            foreach(var wave in waves)foreach(var s in Scenarios().Where(s=>s.tech==techs[0])){
                s.accuracy=reference;
                Cell Find(int tech){var c=s.Copy();c.tech=tech;return found[(wave,c.Simplest(world).Key)];}
                foreach(int i in fighting){
                    var g=new Gain{wave=wave,setup=s,tech=i};
                    int same=0,safe=0,doomed=0;
                    foreach(int set in techs)if((set&Bit(i))==0 && have.Contains(set|Bit(i))){
                        Cell a=Find(set),b=Find(set|Bit(i));
                        if(a==b)same++;else if(Math.Max(a.Damage,b.Damage)<.5)safe++;else if(Math.Min(a.Damage,b.Damage)>99.5)doomed++;
                        g.pairs++;g.damage+=a.Damage-b.Damage;g.time+=a.Time-b.Time;
                        g.lost+=100.0*a.lost/a.n-100.0*b.lost/b.n;g.best=Math.Max(g.best,a.Damage-b.Damage);
                    }
                    if(g.pairs==0)continue;
                    // A zero can mean three different things.
                    g.why=same==g.pairs?"Not used by this crew or kit":same+safe==g.pairs?"No damage to save":same+doomed==g.pairs?"Bucket lost either way":"";
                    g.damage/=g.pairs;g.time/=g.pairs;g.lost/=g.pairs;gains.Add(g);
                }
            }
            return gains;
        }

        void Go(){
            var scenarios=Scenarios().ToList();
            var found=new Dictionary<(Wave,string),Cell>();var cells=new List<Cell>();
            Cell At(Wave w,Setup s,float a){
                var c=s.Copy();c.accuracy=a;c=c.Simplest(world);
                if(!found.TryGetValue((w,c.Key),out var cell)){cells.Add(cell=new Cell{wave=w,setup=c});found[(w,c.Key)]=cell;}
                return cell;
            }
            var lines=waves.SelectMany(w=>scenarios.Select(s=>(w,s,line:accuracy.Select(a=>At(w,s,a)).ToArray()))).ToList();
            Console.WriteLine("{0:N0} situations, {1:N0} of them different",lines.Count*accuracy.Count,cells.Count);
            Simulate(cells);
            var curves=lines.Select(l=>Judge(l.line)).ToList();
            var gains=techs.Count>2?Upgrades(found):new List<Gain>();

            // A wide sweep belongs in the report.
            int at=accuracy.IndexOf(reference);
            Console.WriteLine();
            Console.WriteLine("At {0:0.#}% accuracy, aiming for {1:0.#} to {2:0.#}% damage",reference*100,low,high);
            Console.WriteLine("{0,-18}{1,-5}{2,-24}{3,14}{4,8}{5,12}{6,7}{7,7}  {8}","wave","crew","kit","damage %","lost %","time s","par %","skill","verdict");
            for(int i=0;i<Math.Min(lines.Count,80);i++){
                var (w,s,line)=lines[i];var c=line[at];var v=curves[i];
                string kit=TechName(s.tech)+(gates.Count>1?" "+s.gates:"")+(stones.Count>1?" "+s.stone+"st":"")+(wards.Count>1?" "+WardName(s.ward):"");
                Console.WriteLine("{0,-18}{1,-5}{2,-24}{3,14}{4,8:0.0}{5,12}{6,7}{7,7:0}  {8}",Cut(w.name,17),s.crew,Cut(kit,23),
                    c.Damage.ToString("0.0")+" +/-"+c.DamageMargin.ToString("0.0"),100.0*c.lost/c.n,c.Time.ToString("0")+" +/-"+c.TimeMargin.ToString("0.0"),
                    v.par<0?"never":v.par<=accuracy[0]*100+.01?"any":v.par.ToString("0"),v.skill,v.verdict);
            }
            if(lines.Count>80)Console.WriteLine("... and {0:N0} more in the report",lines.Count-80);
            Console.WriteLine("par: lowest accuracy that keeps damage within the target. skill: damage at {0:0.#}% minus damage at {1:0.#}%.",accuracy[0]*100,accuracy[accuracy.Count-1]*100);

            Directory.CreateDirectory(output);
            using(var f=new StreamWriter(Path.Combine(output,"results.csv"))){
                f.WriteLine("wave,players,crew,tech,gates,stone,ward,accuracy,rounds,damage,damage_margin95,damage_p10,damage_p50,damage_p90,lost_pct,lost_low95,lost_high95,stalled_pct,time_s,time_margin95,clear_time_s,leaks");
                foreach(var (w,s,line) in lines)for(int a=0;a<line.Length;a++){
                    var c=line[a];var r=c.LostRange();
                    f.WriteLine(string.Join(",",Quote(w.name),s.Players,s.crew,TechName(s.tech),s.gates,s.stone,WardName(s.ward),N(accuracy[a]*100),c.n,
                        N(c.Damage),N(c.DamageMargin),c.Percentile(.1),c.Percentile(.5),c.Percentile(.9),N(100.0*c.lost/c.n),N(r.low),N(r.high),
                        N(100.0*c.stalled/c.n),N(c.Time),N(c.TimeMargin),c.cleared>0?N(c.Clear):"",N(c.Leaks)));
                }
            }
            string upgrades=Path.Combine(output,"upgrades.csv");
            if(gains.Count==0)File.Delete(upgrades);     // Never leave an older run's numbers beside new ones.
            else using(var f=new StreamWriter(upgrades)){
                f.WriteLine("wave,crew,gates,stone,ward,accuracy,upgrade,damage_saved,most_damage_saved,lost_pct_saved,time_saved_s,sets_compared,why_zero");
                foreach(var g in gains)f.WriteLine(string.Join(",",Quote(g.wave.name),g.setup.crew,g.setup.gates,g.setup.stone,WardName(g.setup.ward),
                    N(reference*100),Night.TechNames[g.tech],N(g.damage),N(g.best),N(g.lost),N(g.time),g.pairs,g.why));
            }
            string report=Path.Combine(output,"report.html");
            string page=File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"..","report.html"));
            File.WriteAllText(report,page.Replace("/*DATA*/null",Json(cells,lines.SelectMany(l=>l.line),curves,gains)),new UTF8Encoding(false));
            Console.WriteLine("\nReport: "+Path.GetFullPath(report));
            if(open)Process.Start(new ProcessStartInfo(Path.GetFullPath(report)){UseShellExecute=true});
        }
        static string Cut(string s,int n)=>s.Length<=n?s:s.Substring(0,n-1)+"~";
        static string N(double v)=>Math.Round(v,2).ToString(I);
        static string Quote(string s)=>s.IndexOfAny(new[]{',','"'})<0?s:"\""+s.Replace("\"","\"\"")+"\"";
        static string S(string s)=>"\""+s.Replace("\\","\\\\").Replace("\"","\\\"").Replace("<","\\u003c").Replace("\t"," ")+"\"";
        static string List(IEnumerable<string> items)=>"["+string.Join(",",items)+"]";

        // Lines are stored in order: wave, crew, tech, gates, stone, ward, then accuracy.
        string Json(List<Cell> cells,IEnumerable<Cell> all,List<Curve> curves,List<Gain> gains){
            var place=new Dictionary<Cell,int>();for(int i=0;i<cells.Count;i++)place[cells[i]]=i;
            return "{\"wave\":"+List(waves.Select(w=>S(w.name)))+",\"crew\":"+List(crews.Select(S))+",\"tech\":"+List(techs.Select(t=>S(TechName(t))))+
                ",\"gates\":"+List(gates.Select(S))+",\"stone\":"+List(stones.Select(s=>s.ToString()))+",\"ward\":"+List(wards.Select(w=>S(WardName(w))))+
                ",\"accuracy\":"+List(accuracy.Select(a=>N(a*100)))+",\"at\":"+accuracy.IndexOf(reference)+",\"low\":"+N(low)+",\"high\":"+N(high)+
                ",\"lift\":"+N(world.lift*100)+",\"gem\":"+N(world.gem)+
                ",\"index\":"+List(all.Select(c=>place[c].ToString()))+
                ",\"cells\":"+List(cells.Select(c=>{var r=c.LostRange();return List(new[]{c.n,c.Damage,c.DamageMargin,c.Percentile(.1),c.Percentile(.5),c.Percentile(.9),
                    100.0*c.lost/c.n,r.low,r.high,100.0*c.stalled/c.n,c.Time,c.TimeMargin,c.Clear,c.Leaks}.Select(N));}))+
                ",\"curves\":"+List(curves.Select(c=>"["+N(c.par)+","+N(c.skill)+","+S(c.verdict)+"]"))+
                ",\"gains\":"+List(gains.Select(g=>List(new[]{waves.IndexOf(g.wave).ToString(),crews.IndexOf(g.setup.crew).ToString(),gates.IndexOf(g.setup.gates).ToString(),
                    stones.IndexOf(g.setup.stone).ToString(),wards.IndexOf(g.setup.ward).ToString(),S(Night.TechNames[g.tech]),N(g.damage),N(g.best),N(g.lost),N(g.time),S(g.why)})))+"}";
        }
    }
}
