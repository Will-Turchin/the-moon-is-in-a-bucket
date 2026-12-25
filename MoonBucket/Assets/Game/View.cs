using System;
using System.Collections.Generic;
using static System.Math;

namespace Pond {
    public abstract partial class View {
        public const int Cream=0xffedbc,Gold=0xffc35d,Ink=0x261722,Mint=0x94f5cf,Pink=0xff8777,
            Ore=0xe3aaff,Wood=0x824836,Oak=0xb16b42,Blue=0x97e5ff;
        protected static V P(float x,float y,float z)=>new V(x,y,z);
        static float S(float t)=>(float)Sin(t);
        static float C(float t)=>(float)Cos(t);
        static float Sat(float t)=>Min(1,Max(0,t));
        struct Prop {public string id; public Pose pose;public float radius;}
        struct Flame {public V p;public float reach,size;public int hue;}
        readonly List<Prop> forest=new List<Prop>(),tunnel=new List<Prop>();
        readonly List<Flame> fires=new List<Flame>(),below=new List<Flame>();
        readonly List<Prop> glow=new List<Prop>();
        readonly float[] lights=new float[48],distances=new float[12];
        readonly Night title=new Night(205);
        Night active;
        protected V eye,dir;
        Pose camera;
        float clock,dt;
        int seed=-1;
        bool Visible(V p,float r){
            V v=p-eye;float d=v.Dot(dir);
            return d> -r && d<76+r && v.Dot(v)<(d*2.35f+3*r)*(d*2.35f+3*r);
        }
        public void Prepare(Play app,float delta){
            dt=Min(.1f,Max(.001f,delta));clock+=dt;
            eye=app.eye;dir=app.dir;
            if(app.s==null){
                eye=P(2.64f+.24f*S(clock*.21f),1.27f+.04f*S(clock*.34f),-3.2f);
                dir=(P(-1.24f,1.34f,-.96f)-eye).Unit;
            }
            camera=Pose.At(eye,dir.Yaw,dir.Pitch);
            if((app.s??title).g.seed!=seed)Landscape((app.s??title).g);
        }
        void Landscape(Grove g){
            seed=g.seed;forest.Clear();tunnel.Clear();fires.Clear();below.Clear();
            Ground(g,false);Ground(g,true);
            var rng=new Random(seed);
            float R(float a,float b)=>a+(b-a)*(float)rng.NextDouble();
            var items=forest;
            void Put(string id,Pose pose,float radius)=>items.Add(new Prop{id=id,pose=pose,radius=radius});
            void Set(string id,V p,float yaw=0,float scale=1,float radius=2)=>Put(id,Pose.At(p,yaw).Scale(scale),radius*scale);
            void Lamp(V pos,float yaw){
                Set("Crook",pos,yaw,1,4);
                fires.Add(new Flame{p=Pose.At(pos,yaw).Point(.9f,2.32f,0),reach=6.9f,size=1.86f});
            }
            Set("Lodge",P(-13,0,-8),0,1,12);
            foreach(int i in new[]{-1,1}){
                fires.Add(new Flame{p=P(-13+i*3,2.4f,-2.58f),size=2.9f,reach=6});
                fires.Add(new Flame{p=P(-7.72f,2.3f,-8+i*2),size=2.8f,reach=6});
                fires.Add(new Flame{p=Grove.Dock+P(i*1.51f,3.13f,-1.89f),size=1.6f,reach=6});
            }
            Lamp(P(-7,0,-2.9f),38);Lamp(P(6.71f,0,-5.99f),175);
            Lamp(P(1.9f,0,12.4f),13);Lamp(P(-3.5f,0,21),140);
            for(int i=0;i<212;i++){
                float x=R(-34,34),z=R(-27,52);
                if(i<110)x=(i%2*2-1)*R(20,35);
                else z=i%2==0?R(36,52):R(-29,-20);
                float h=R(.78f,1.69f);
                Set("Fir"+(i<54?i%2:2),P(x,0,z),R(0,360),h,13);
                if(i%2==0)Set("Crag",P(x,0,z),R(0,360),R(1.8f,4));
            }
            for(int l=0;l<2;l++){
                int side=l*2-1;
                for(int z=7;z<28 && l==g.root;z++){
                    V a=g.Path(l,z,true).Up(-.59f),b=g.Path(l,z+1,true).Up(-.59f);
                    Put("Root",Pose.Span(a,b,1),2);
                    if(z%4==0)Set("Waxcaps",a.Up(.57f),0,.77f);
                }
                Lamp(g.Path(l,12)+P(2.7f*side,0,0),l*180);
                Lamp(g.Path(l,25)+P(-2.95f*side,0,0),180+l*180);
                Set("Briar",g.Path(l,29),side*22,1.24f,11);
                Set("Briar",P(side*17,0,3),90,1.46f,11);
                for(int i=0;i<9;i++){
                    V a=P(side*R(17.9f,20.4f),-.21f,R(-9,32));
                    Set("Crag",a,R(0,360),R(1,2.3f));
                }
            }
            Set("Briar",P(0,0,27),5,1.43f,11);
            for(int i=0;i<12;i++){
                float x=R(-5,5);
                Set("Fir"+i%2,P(x,-.5f,R(29,39)),R(0,360),R(.76f,1.13f),12);
            }
            for(int i=0;i<880;i++){
                float x=R(-18,18),z=R(-11,33);
                float d=Abs(x-g.Path(x<0?0:1,Max(z,0)).x);
                if(d<1.76f || z<2 && Abs(x)<3 || z<0 && Abs(z-x*.32f)<1)continue;
                V v=P(x,-.022f,z);
                float h=R(.54f,1.33f);
                if(i%16==0){
                    Set("Waxcaps",v,0,h);
                    fires.Add(new Flame{p=v.Up(.34f*h),size=.87f*h,hue=4});
                } else if(i%21==0)Set("Toadstools",v,0,h*.74f);
                else if(i%8==0 && d>3.6f)Set("Crag",v,R(0,360),h*.59f);
                else Set(i%4==0?"Scree":"Sedge",v,R(0,360),h);
            }
            for(int i=0;i<4;i++)Set("Posts",g.pads[i]);
            Pose line=Pose.At(P(-7.04f,2.94f,-2.91f),-50);
            line.x=P(-5.75f,.5f,.27f);line.y=P(0,5.75f,0);line.z=P(0,0,5.75f);
            Put("Pennants",line,7);
            for(int side=-1;side<=1;side+=2){
                line=Pose.At(P(17*side,5.4f,3));
                line.x=P(side*2.75f,1.1f,8.4f);line.y=P(0,8.6f,0);line.z=P(-8.6f,0,0);
                Put("Pennants",line,10);
            }
            Set("Orebin",P(-2.75f,0,-10.64f),14);
            Set("Orebin",P(-3.61f,0,-11.28f),-16,.89f);
            Set("Frame",Grove.Winch);Set("Base",g.sling);
            items=tunnel;
            Set("Orebin",Grove.Cell(0,1)+P(-1.39f,0,-1.02f),12,.73f);
            for(int x=-g.width-2;x<=g.width+2;x++)
            for(int z=0;z<=g.length;z++){
                if(g.Tile(x,z)==-2)continue;
                V p=Grove.Cell(x,z);
                if(x!=0 || z!=0)Set("Vault",p,90*rng.Next(4),1,6);
                for(int j=0;j<4;j++){
                    V d=V.Aim(90*j),q=p+d*4;
                    if(g.Tile(Grove.X(q),Grove.Z(q))==-2)Set("Face",p+d*2.15f,180+90*j,1,5);
                }
                if(z%2==1 && (x==0 || x==g.side*g.width)){
                    V cross=p+P(0,0,.83f);
                    Set("Pitprop",cross,0,1,5);
                    below.Add(new Flame{p=cross+P(-1.27f,2.39f,.24f),reach=7.7f,size=1.85f});
                    Set("Waxcaps",p+P(1.54f,0,-1.18f));
                }
                for(int i=0;i<3;i++)Set("Scree",p+P((i%2*2-1)*1.68f,0,R(-2,2)),R(0,360),R(.41f,1.04f));
            }
        }
        void Halo(V p,float r,int hue=0){
            if(!Visible(p,r))return;
            var m=camera.Scale(r);m.p=p+(eye-p).Unit*Min(r*.29f,(eye-p).Len*.34f);
            glow.Add(new Prop{id="Veil"+hue,pose=m});
        }
        void Shadow(V p,float w,float d){
            glow.Add(new Prop{id="Veil3",pose=new Pose(p.Up(.026f),P(w,0,0),P(0,0,d),P(0,1,0))});
        }
        void Illuminate(V p,float power){
            float d=(eye-p).Len;
            for(int i=0;i<12;i++){
                if(d>=distances[i])continue;
                for(int k=11;k>i;k--){
                    distances[k]=distances[k-1];Array.Copy(lights,k*4-4,lights,k*4,4);
                }
                distances[i]=d;lights[i*4]=p.x;lights[i*4+1]=p.y;lights[i*4+2]=p.z;lights[i*4+3]=power;break;
            }
        }
        void DrawProps(List<Prop> props){
            foreach(var o in props)if(Visible(o.pose.p,o.radius))Stamp(o.id,o.pose);
        }
        void Beam(string id,V a,V b,float r){if((b-a).Len>.001f)Stamp(id,Pose.Span(a,b,r));}
        void Cavern(Night s){
            Stamp("Shale",Pose.At(new V()));DrawProps(tunnel);
            for(int i=0;i<s.rock.Length;i++){
                if(s.rock[i]==0)continue;
                Rock r=s.g.rocks[i];V p=r.Pos;
                if(!Visible(p,5)||(eye-p).Len>32)continue;
                for(int j=0;j<4;j++){
                    V d=V.Aim(90*j),q=p+d*4;
                    int near=s.g.Tile(Grove.X(q),Grove.Z(q));
                    if(near==-2 || near>=0 && s.rock[near]>0)continue;
                    Pose a=Pose.At(p+d*1.88f,j*90);
                    Stamp("Face",a);
                    for(int k=0;k<s.rock[i];k++){
                        var m=a.Move((k%2-.5f)*1.18f,.48f+.68f*k,.22f);
                        Stamp(r.ore>0?"Amethyst":"Azurite",m.Roll(26*S(k+i)));
                        Halo(m.Point(0,.31f,.43f),1.34f,r.ore>0?2:4);
                    }
                }
            }
        }
        void Clearing(Night s,bool menu){
            var sky=camera.Move(0,0,69);
            sky.x=sky.x*180;sky.y=sky.y*85;
            Stamp("Veil6",sky);
            Stamp("Loam",Pose.At(new V()));DrawProps(forest);
            for(int i=0;i<18;i++){
                float x=21*C(i*4.56f)+.25f*S(.39f*clock+i);
                V pos=P(x,9,11+23*S(i*2.34f));
                if((pos-eye).Len<6)continue;
                var a=Pose.At(pos,dir.Yaw);
                a.x=a.x*(3.1f+1.1f*C(i*73));
                a.y=P(5,12,2);
                glow.Add(new Prop{id="Veil7",pose=a,radius=9});
            }
            float t=clock;
            for(int k=0;k<4;k++){
                V pad=s.g.pads[k];
                if(s.gates[k]>0){
                    var a=Pose.At(pad);
                    float built=Sat((clock-builtAt[k])*4.3f);
                    a.y=a.y*((.74f+.26f*s.gates[k]/100)*(.06f+.94f*built)+.087f*S(built*3.141593f));
                    Stamp("Wattle",a);Shadow(pad,2.4f,.85f);
                }
                for(int i=-1;i<=1;i+=2)Halo(pad+P(1.6f*i,1.5f,0),.69f);
            }
            Stamp("Pail",Pose.At(new V()));Shadow(new V(),1.8f,1.57f);
            V moon=P(0,1.32f+.054f*S(2*t)+s.rise*12,0);
            Stamp("Luna",Pose.At(moon,t*5));Halo(moon,2.7f,5);Halo(moon,1.27f);
            for(int j=0;j<22;j++){
                V q=moon+V.Aim(j*137+t*18)*(.83f+.41f*C(j*68)) + P(0,.96f*S(t+j*173),0);
                Stamp("Glimmer",Pose.At(q).Scale(.012f+.031f*(1+S(j+t*3))));
            }
            if(s.ward>0)for(int i=0;i<31;i++){
                var p=V.Aim(i*360/31f+t*69)*2.22f;
                Stamp("Wisp",Pose.At(p.Up(.84f+.51f*S(i*.61f+3*t))).Scale(.129f));
                Halo(p.Up(.79f),.8f,4);
            }
            Stamp("Spool",Pose.At(Grove.Winch.Up(1.22f)).Tilt(s.lift*139));
            Beam("Cord",Grove.Winch+P(0,1.48f,-.21f),Grove.Dock+P(1.94f,4.16f,.78f),.047f);
            Shadow(Grove.Winch,1.3f,1.3f);
            V baseP=s.g.sling.Up(1.29f);
            if(s.mount<0 || menu || (eye-baseP).Len>1.1f){
                var m=Pose.At(baseP,s.heading);
                Bow(m,s.bolt/.16f);
                if(!menu && s.mount<0)for(int i=-1;i<=1;i+=2){
                    V a=s.g.sling.Up(.041f),d=V.Aim(s.heading+i*s.Arc);
                    for(int j=2;j<16;j++)Beam("WispRay",a+d*j,a+d*(j+.35f),.017f);
                }
            }
            if(s.bolt>0)Spell(baseP,s.beam,s.bolt/.16f);
            Shadow(s.g.sling,1.91f,1.91f);
            foreach(var f in s.foes)Enemy(f,s);
            for(int i=0;i<112;i++){
                V p=P(17*S(i*37)+S(t+i),1.8f+1.57f*S(i*71+t*.7f),11+20*C(i*111)+C(t+i));
                if(!Visible(p,.2f))continue;
                Stamp("Glimmer",Pose.At(p).Scale(.019f+.011f*S(i+t*4)));
                Halo(p,.27f);
            }
        }
        void Lift(Night s){
            Stamp("Derrick",Pose.At(Grove.Dock));
            V deck=Grove.Dock.Up(s.lift);
            Stamp("Deck",Pose.At(deck));
            for(int j=0;j<4;j++){
                V n=V.Aim(j*90),corner=P(j%2==0?1.8f:-1.8f,0,j<2?1.8f:-1.8f);
                Beam("Cord",deck+corner,Grove.Dock.Up(4.24f)+corner,.046f);
                for(int k=0;k<2;k++)Stamp("Face",Pose.At(Grove.Dock.Up(-4*(k+1))+n*2.24f,j*90+180));
            }
        }

        void Bow(Pose m,float recoil){
            float pull=Sat(recoil);
            m=m.Tilt(-10*pull);
            Stamp("Bow",m);
            V center=m.Point(0,.29f,-.22f+.44f*pull);
            for(int i=-1;i<=1;i+=2)Beam("Cord",m.Point(i*1.16f,.61f,.31f),center,m.x.Len*.027f);
            Stamp("Spark",new Pose(center,m.x,m.y,m.z).Scale(.214f-.109f*pull));
            Halo(center,.8f*m.x.Len,2);
        }
        void Spell(V a,V b,float life){
            float f=Sat(1-life);
            V head=a+(b-a)*Sat(f*1.49f+.15f);
            V tail=a+(b-a)*Sat(f*1.28f-.35f);
            Beam("SparkRay",tail,head,.044f);
            Stamp("Spark",Pose.At(head,clock*326).Scale(.144f));
            Halo(head,.96f,2);
            for(int j=0;j<8;j++){
                V p=head+(tail-head)*(j*.115f)+V.Aim(78*j,35*j)*(.15f*S(6*f+j));
                Stamp("Spark",Pose.At(p,17*j,49*j).Scale(.057f));
            }
        }
        void Enemy(Pest f,Night s){
            V p=f.Pos(s.g);
            if(!Visible(p,4))return;
            bool big=f.kind==2,cap=f.kind==1;
            float yaw=(s.g.Path(f.lane,f.z-.1f,cap)-s.g.Path(f.lane,f.z,cap)).Yaw;
            bool attack=f.z<=.87f;
            for(int j=f.lane;j<4;j+=2)attack|=s.gates[j]>0 && Abs(f.z-s.g.pads[j].z-(big?1.35f:.72f))<.02f;
            float phase=clock*(big?5.6f:cap?10.7f:13.4f)+f.id;
            float step=attack?0:S(phase);
            float beat=(clock*(big?.83f:1.52f)+f.id*.381f)%1;
            float hit=attack?Motion.Strike(beat):0;
            float flinch=Sat(f.flash/.13f);
            var root=Pose.At(p,yaw);
            float bounce=(big?.074f:.086f)*Abs(step);
            var body=root.Move(0,(big?1.52f:.85f)+bounce-.082f*hit,.12f*hit).Tilt(14*hit-22*flinch).Roll(step*(big?4:9));
            Shadow(p,big?1.81f:.92f,big?1.19f:.72f);
            if(big)Shadow(p,2.8f,2.25f);
            Stamp(big?"Stump":cap?"Spore":"Nut",body);
            if(!big)Stamp(cap?"Cap":"Cupule",body.Move(0,.266f,0).Roll(5*S(phase-.46f)));
            else Halo(body.Point(0,.31f,1.11f),.87f);
            for(int i=-1;i<=1;i+=2){
                string suffix=i<0?"L":"R";
                float raised=attack?0:Max(0,C(phase)*i);
                float angle=step*i*38;
                var hip=root.Move(i*(big?.38f:.139f),.578f+.17f*raised-.09f*step*step,-step*i*.074f);
                Stamp((big?"Boot":"Foot")+suffix,hip.Tilt(angle));
                var arm=body.Move((big?.86f:.345f)*i,big?.44f:0,0);
                Stamp((big?"Claw":"Twig")+suffix,arm.Tilt(27*step*i-92*hit-12).Scale(big?1.94f:.84f));
            }
            if(f.flash>0)for(int i=0;i<5;i++)
                Stamp("Ember",body.Move(S(i*18)*.49f,.18f+.48f*C(i*18),big?1.16f:.55f).Roll(i*43).Scale(.092f*flinch));
        }

        readonly V[] prev=new V[2];
        readonly float[] stride=new float[2],moving=new float[2];
        readonly int[] shots=new int[2];
        readonly float[] gates=new float[4],builtAt=new float[4];
        int lastAuto,lastKills,lastStone,lastResult,lastCarrier,lastMount,lastBag,steps;
        float lastTime,liftSound,hurtSound,health;
        bool lastMove,lastWide,lastUsed;
        struct Burst {public V p;public float start;public string id;}
        readonly List<Burst> bursts=new List<Burst>();
        readonly Dictionary<int,V> living=new Dictionary<int,V>();
        void Scatter(V p,string id)=>bursts.Add(new Burst{p=p,start=clock,id=id});
        void Events(Night s,int me){
            bool fresh=active!=s;
            if(fresh){
                active=s;living.Clear();bursts.Clear();steps=0;stride[0]=stride[1]=0;
                if(s!=title)Cue("bookOpen",.75f);
            }
            for(int i=0;i<s.count;i++){
                var b=s.players[i];float travel=fresh?0:(b.pos-prev[i]).Flat.Len;
                if(travel>.86f)travel=0;
                moving[i]=Max(moving[i]-dt*5,Sat(travel*9/dt*.1f));
                stride[i]+=travel*3.15f;
                if(i==me && (int)(stride[i]/PI)>steps){
                    Cue(steps%3==0?"footstep00":steps%3==1?"footstep04":"footstep07",.24f,b.pos.y<0?.77f:1.06f);
                    steps=(int)(stride[i]/PI);
                }
                prev[i]=b.pos;
                if(!fresh && shots[i]!=b.shot){
                    float volume=i==me?.41f:.17f;
                    Cue(b.pick?b.hit?"chop":"knifeSlice":s.mount==i?"launch":"cast",volume,.97f+.071f*S(b.shot*42));
                    if(b.hit){
                        if(b.pick){
                            Cue("glass_02",volume*.84f,1.2f);
                            V d=V.Aim(b.yaw,b.pitch);
                            float range=Max(.43f,(b.beam-b.Eye).Dot(d)-2.12f);
                            Scatter(b.Eye+d*range,"Spark");
                        }else Cue("hit_02",.38f);
                    }
                }
                shots[i]=b.shot;
            }
            if(!fresh){
                if(s.kills>lastKills && s.result==0){
                    Cue("chop",.32f,.71f);
                    foreach(var kv in living){
                        bool found=false;foreach(var f in s.foes)if(f.id==kv.Key){found=true;break;}
                        if(!found)Scatter(kv.Value,"Ember");
                    }
                }
                if(s.autoShots!=lastAuto && eye.y> -3)Cue("launch",.19f,1.3f);
                if(s.wide!=lastWide || s.mount!=lastMount)Cue("metalLatch",.59f);
                if(s.stone>lastStone)Cue("handleCoins",.58f);
                if(s.players[me].bag>lastBag)Cue("burst",.29f);
                if(s.carrier!=lastCarrier)Cue("cloth1",.5f);
                if(s.used!=lastUsed)Cue("ward",.84f);
                if(s.time>=153 && lastTime<153)Cue("bell_02",.66f);
                if(s.result!=lastResult)Cue(s.result==1?"ward":"doom",.73f);
                if((s.time>=34 && lastTime<34)||(s.time>=178 && lastTime<178))Cue("gong_01",.86f,.72f);
                if(s.Moving!=lastMove)Cue(s.Moving?"creak1":"slam_03",.43f);
                if(s.Moving && clock>liftSound){
                    liftSound=clock+(s.cranking?.34f:.77f);
                    Cue("creak3",.28f,s.cranking?1.39f:.76f);
                }
                if(s.hp<health && clock>hurtSound){hurtSound=clock+.63f;Cue("wooden_01",.36f,.74f);}
            }
            for(int k=0;k<4;k++){
                bool built=s.gates[k]>0;
                if(fresh)builtAt[k]=clock-1;
                if(!fresh && built!=(gates[k]>0)){
                    builtAt[k]=clock;
                    Cue(built?"wooden_01":"slam_03",.44f);
                    Scatter(s.g.pads[k].Up(.57f),built?"Glimmer":"Ember");
                }
                gates[k]=s.gates[k];
            }
            living.Clear();foreach(var f in s.foes)living[f.id]=f.Target(s.g);
            lastAuto=s.autoShots;lastBag=s.players[me].bag;lastStone=s.stone;lastKills=s.kills;lastResult=s.result;
            lastMount=s.mount;lastWide=s.wide;lastTime=s.time;health=s.hp;lastCarrier=s.carrier;lastUsed=s.used;lastMove=s.Moving;
        }
        void GoblinModel(Pose m,int i,Goblin b,bool carrying){
            float walk=moving[i]*S(stride[i]),spark=Sat(b.spark/(b.pick?.22f:.13f));
            float bob=.016f*S(clock*2.8f)+.046f*Abs(walk);
            var body=m.Move(0,.776f+bob,0).Roll(4*walk);
            if(carrying)body=body.Tilt(-8);
            Stamp("Coat"+i,body);
            Stamp("Witch"+i,body.Move(0,.661f,0).Tilt(-b.pitch*.49f+3*S(clock*2.2f)));
            for(int j=-1;j<=1;j+=2){
                bool mounted=active.mount==i;
                bool crank=active.cranking && (b.pos-Grove.Winch).Len<2.35f;
                float reach=carrying?-57:mounted?-49:crank?-57+24*S(active.lift*2.426f):-15+j*walk*36-(j==1?spark*68:0);
                var arm=body.Move(j*.294f,.286f,0).Tilt(reach);
                Stamp("Sleeve"+i,arm);
                if(j==1&&!carrying&&!mounted&&!crank)Stamp(b.pick?"Pick":"Staff",arm.Move(.031f,-.536f,.25f).Tilt(39).Scale(1.43f));
                Stamp(j<0?"FootL":"FootR",m.Move(j*.09f,.55f,0).Tilt(-j*walk*42).Scale(.9f));
            }
            Shadow(m.p,1,.71f);
        }
        void Hands(Night s,int me){
            var hero=s.players[me];
            float walk=moving[me];
            var m=camera.Move(.017f*walk*S(stride[me]),.012f*walk*C(stride[me]*2)+.004f*S(clock*2.33f),0);
            string glove="Grip"+me;
            if(s.carrier==me){
                Stamp("Turnip",m.Move(0,-.361f,.584f).Scale(.42f));
                for(int i=-1;i<=1;i+=2)Stamp(glove,m.Move(i*.221f,-.296f,.463f).Roll(i*19));
            }else if(s.mount==me){
                var bow=m.Move(0,-.301f,.582f).Scale(.334f);
                Bow(bow,hero.spark/.13f);
                for(int i=-1;i<=1;i+=2)Stamp(glove,bow.Move(i*.97f,-.17f,-.032f).Scale(2.72f));
            }else if(s.cranking && (hero.pos-Grove.Winch).Len<2.35f){
                float a=s.lift*2.426f;
                V handle=Grove.Winch+P(.998f,1.22f+.48f*C(a),.48f*S(a));
                var grip=Pose.At(handle,(handle-eye).Yaw);
                Stamp(glove,grip.Roll(79).Tilt(9).Scale(1.37f));
            }else{
                bool pick=hero.cool>0 ? hero.pick : hero.pos.y< -6;
                float phase=1-Sat(hero.cool/(pick?.32f:.39f));
                float swing=Motion.Mine(phase);
                float thrust=pick?swing:Motion.Cast(phase);
                var wrist=m.Move(.342f-.144f*thrust,-.329f+.158f*thrust,.554f+.104f*thrust)
                    .Roll(-1+16*thrust).Scale(.85f);
                var hand=wrist.Tilt(34+thrust*(pick?32:26));
                Stamp(glove,wrist.Tilt(19-6*thrust));Stamp(pick?"Pick":"Staff",hand);
                if(!pick)Halo(hand.Point(0,.414f,.023f),.179f,2);
            }
        }
        public void Scene(Play app){
            bool menu=app.s==null;Night s=app.s??title;int me=menu?0:app.me;
            Events(s,me);
            glow.Clear();Array.Clear(lights,0,48);
            for(int i=0;i<12;i++)distances[i]=100;
            Illuminate(P(0,1.36f+s.rise*12,0),5.3f);
            Illuminate(s.g.sling.Up(1.49f),-3.68f);
            foreach(var fire in eye.y< -5?below:fires){
                if(fire.reach!=0)Illuminate(fire.p,fire.reach+.27f*S(10*clock+fire.p.x));
                Halo(fire.p,fire.size,fire.hue);
            }
            if(eye.y< -3)foreach(var r in s.g.rocks){
                if(s.rock[s.g.Tile(r.x,r.z)]>0)Illuminate(r.Pos.Up(1.54f),-5.47f);
            }
            Light(eye,lights);
            Layer(0);
            if(eye.y> -8)Clearing(s,menu);
            if(eye.y<0 || (eye-Grove.Dock).Len<6)Cavern(s);
            Lift(s);
            if(menu){
                GoblinModel(Pose.At(P(.97f,0,.64f),146),1,s.players[1],false);
                GoblinModel(Pose.At(P(-1.42f,0,-.27f),135),0,s.players[0],false);
            }
            for(int i=0;!menu && i<s.count;i++){
                Goblin b=s.players[i];
                if(i!=me || s.result==1){
                    V feet=s.mount==i?s.g.sling-V.Aim(b.yaw)*.77f:b.pos;
                    GoblinModel(Pose.At(feet,b.yaw),i,b,s.carrier==i);
                }
                if(b.spark>0 && !b.pick){
                    V from=i==me?camera.Point(s.mount==i?0:.21f,-.127f,.76f):b.Eye;
                    Spell(from,b.beam,b.spark/.13f);
                }
            }
            if(!s.used && s.carrier!=me && Visible(s.turnip,2)){
                V p=s.turnip.Up(.72f);
                if(s.carrier>=0)p+=V.Aim(s.players[s.carrier].yaw+26)*.718f;
                Stamp("Turnip",Pose.At(p,s.carrier>=0?s.players[s.carrier].yaw:clock*16).Scale(s.carrier>=0?.81f:1));Halo(p,1.57f,2);
            }
            for(int i=bursts.Count-1;i>=0;i--){
                var b=bursts[i];float a=(clock-b.start)*1.72f;
                if(a>=1){bursts.RemoveAt(i);continue;}
                Halo(b.p,(1-a)*1.63f,b.id=="Spark"?2:0);
                for(int j=0;j<14;j++){
                    V p=b.p+V.Aim(j*137,j*53)*a*1.46f+P(0,a*(1.74f-2*a),0);
                    Stamp(b.id,Pose.At(p,j*39,clock*452+j*18).Scale(.103f*(1-a)));
                }
            }
            Layer(1);DrawProps(glow);glow.Clear();
            if(!menu && s.result==0){
                Layer(2);Hands(s,me);
                Layer(3);DrawProps(glow);
            }
            Layer(4);
        }
    }
}

