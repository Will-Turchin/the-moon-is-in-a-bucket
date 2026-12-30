using System;
using System.Collections.Generic;

namespace Pond {
    // The captive. Both players derive it from the replicated night, so it needs no
    // network state of its own: it floats, listens for the forest and pushes real waves.
    public sealed class Moon {
        public const float Radius=.33f, Rim=1f, Floor=.16f;
        public const int N=64;
        public const float Span=.72f;          // Half-width of the simulated square.
        const float Cell=2*Span/N, Step=1f/120;
        // A film's hold on the moon: where it hangs, how large and how full.
        public struct Cue {public V p;public float size,phase;}
        public struct Drop {public V p,v;public float born;}

        public V p=new V(0,.62f,0),v;          // Centre, relative to the bucket.
        public V ax=new V(1,0,0),ay=new V(0,1,0),az=new V(0,0,1);
        public float level=.80f;               // Water surface. Falls as the bucket fails.
        public float alarm,ward,hurt,dread,phase,escape,size=Radius;
        public V lean;                         // Toward the forest. Length 0..1.
        public V tint=new V(1,.94f,.80f);
        public float power=5;
        public readonly List<Drop> drops=new List<Drop>();
        public readonly float[] texels=new float[N*N*4];
        public bool splashed;                  // Set for one frame when water leaves the bucket.
        readonly float[] h=new float[N*N],vel=new float[N*N],hull=new float[N*N];
        readonly bool[] wet=new bool[N*N];
        readonly Dictionary<int,int> steps=new Dictionary<int,int>();
        readonly Random rng=new Random(77);
        Night night;
        float bank,clock,lastHp;
        int lastKills,shots;
        float wetRadius;
        bool led;

        public static float Inner(float y)=>.535f+.175f*Math.Max(0,Math.Min(1,(y-Floor)/(Rim-Floor)));
        public bool Afloat=>p.y-size<level && escape<=0;
        static float Sat(float t)=>Math.Min(1,Math.Max(0,t));
        static float Ease(float a,float b,float rate,float dt)=>a+(b-a)*(1-(float)Math.Exp(-rate*dt));
        float Rand(float a,float b)=>a+(b-a)*(float)rng.NextDouble();

        void Reset(Night s){
            night=s;Array.Clear(h,0,h.Length);Array.Clear(vel,0,vel.Length);
            drops.Clear();steps.Clear();bank=0;
            lastHp=s.hp;lastKills=s.kills;shots=Shots(s);
            level=Level(s);p=new V(0,level-.12f,0);v=new V();lean=new V();
            alarm=ward=hurt=dread=escape=0;size=Radius;led=false;Shore();
            Displace(0);
        }
        static int Shots(Night s)=>s.players[0].shot+s.players[1].shot+s.autoShots;
        static float Level(Night s)=>.58f+.22f*Sat(s.Health/100);

        void Shore(){
            wetRadius=Inner(level);
            for(int j=0;j<N;j++)for(int i=0;i<N;i++){
                float x=At(i),z=At(j);
                wet[j*N+i]=x*x+z*z<wetRadius*wetRadius;
            }
        }
        static float At(int i)=>(i+.5f)*Cell-Span;
        static int Index(float x)=>Math.Max(1,Math.Min(N-2,(int)((x+Span)/Cell)));
        public float Height(float x,float z)=>h[Index(z)*N+Index(x)];

        // Push down a small patch. The wave equation carries it to the staves and back.
        public void Poke(float x,float z,float radius,float amount){
            int r=(int)(radius/Cell)+1,ci=Index(x),cj=Index(z);
            for(int j=Math.Max(1,cj-r);j<=Math.Min(N-2,cj+r);j++)
            for(int i=Math.Max(1,ci-r);i<=Math.Min(N-2,ci+r);i++){
                float dx=At(i)-x,dz=At(j)-z,d=(float)Math.Sqrt(dx*dx+dz*dz)/radius;
                if(d<1 && wet[j*N+i])h[j*N+i]-=amount*(.5f+.5f*(float)Math.Cos(d*Math.PI));
            }
        }
        // A heavy footfall shakes the staves. Rings close in from the whole rim.
        void Shake(float amount){
            for(int k=0;k<N*N;k++)if(wet[k]){
                float x=At(k%N),z=At(k/N),d=wetRadius-(float)Math.Sqrt(x*x+z*z);
                if(d<.075f)h[k]+=amount*(1-d/.075f);
            }
        }
        void Splash(V at,V drift,int count,float speed){
            for(int i=0;i<count && drops.Count<90;i++){
                V d=V.Aim(Rand(0,360))*Rand(.2f,1);
                drops.Add(new Drop{p=at+d*.05f,v=(d*.6f+drift).Up(Rand(1.2f,2))*speed,born=clock});
            }
            splashed=true;
        }
        void Displace(float gain){
            for(int k=0;k<N*N;k++){
                float dx=At(k%N)-p.x,dz=At(k/N)-p.z,q=size*size-dx*dx-dz*dz,sunk=0;
                if(q>0 && wet[k]){
                    float half=(float)Math.Sqrt(q);
                    sunk=Math.Max(0,Math.Min(p.y+half,level)-(p.y-half));
                }
                h[k]+=(hull[k]-sunk)*gain;hull[k]=sunk;
            }
        }
        void Waves(){
            float sum=0;int n=0;
            float loss=.9935f-.02f*ward;       // The turnip's ward turns the water to glass.
            for(int j=1;j<N-1;j++)for(int i=1;i<N-1;i++){
                int k=j*N+i;if(!wet[k])continue;
                float c=h[k];                  // Dry neighbours mirror the wave: a wooden wall.
                float mean=((wet[k-1]?h[k-1]:c)+(wet[k+1]?h[k+1]:c)+(wet[k-N]?h[k-N]:c)+(wet[k+N]?h[k+N]:c))*.25f;
                vel[k]=(vel[k]+(mean-c)*.62f)*loss;
                h[k]=c+(mean-c)*.05f;              // Viscosity: sheds chop finer than the grid can draw.
            }
            for(int k=0;k<N*N;k++)if(wet[k]){h[k]+=vel[k];sum+=h[k];n++;}
            sum/=Math.Max(1,n);
            for(int k=0;k<N*N;k++)h[k]=wet[k]?Math.Max(-.075f,Math.Min(.075f,h[k]-sum)):0;
        }

        // How the night feels from inside the bucket.
        void Listen(Night s,float dt){
            V pull=new V();float near=0,dive=0;bool close=false;
            foreach(var f in s.foes){
                if(f.kind!=Pest.Bird && f.z>Pest.Edge)continue;    // Still out in the woods.
                close=true;
                V at=f.Pos(s.g).Flat;float d=at.Len;
                float w=(f.kind==2?1.9f:f.kind==Pest.Bird?.6f:1)*Sat(1.12f-d/34);
                pull+=at.Unit*(w*w);near=Math.Max(near,Sat(1.05f-d/(f.kind==2?30:24)));
                if(f.kind==Pest.Bird && f.age>=Pest.Entry && f.Phase>2.8f && f.Phase<Pest.Impact+.15f)
                    dive=Math.Max(dive,Sat((f.Phase-2.8f)/1.2f));
                if(f.kind==2){
                    // Matches the stump's gait in View.Enemy: one ring per footfall.
                    int step=(int)Math.Floor((clock*5.6f+f.id)/Math.PI);
                    if(steps.TryGetValue(f.id,out int old) && old!=step && s.result==0)
                        Shake(.020f*Sat(1.1f-d/34));
                    steps[f.id]=step;
                }
            }
            float want=close?.22f+.78f*near:0;
            // It hears the forest before the witches do. A quiet clearing gets seven seconds' notice.
            foreach(var knock in s.g.knocks){
                float wait=knock.at-s.time;
                if(wait<=0)continue;
                if(wait<7){
                    float notice=Sat((7-wait)/3);
                    pull+=s.g.Path(knock.lane,16).Flat.Unit*(.32f*notice);
                    want=Math.Max(want,.34f*notice);
                }
                break;
            }
            if(s.result!=0){want=s.result<0 && !led?1:.15f;pull=new V();}
            float calm=s.ward>0?1:0;
            ward=Ease(ward,calm,2.4f,dt);
            alarm=Ease(alarm,want*(1-.75f*calm),1.6f,dt);
            dread=Ease(dread,dive*(1-calm),7,dt);
            hurt=Math.Max(0,hurt-dt*2.2f);
            V aim=pull.Len>.001f?pull.Unit*Sat(pull.Len*1.7f)*(1-.8f*calm):new V();
            lean+=(aim-lean)*(1-(float)Math.Exp(-2.2f*dt));
            // The moon waxes as the binding holds: the finish line, readable at a glance.
            phase=s.result>0?1:.30f+.70f*Sat(s.time/Night.Finish);
            V cream=new V(1,.94f,.80f),ember=new V(1,.60f,.34f),glass=new V(.62f,1,.88f);
            V mood=cream+(ember-cream)*Sat(alarm*alarm*1.05f);
            tint=mood+(glass-mood)*(.8f*ward);
            float flicker=s.Health<34 && s.result==0?.12f*(float)Math.Sin(clock*23)*(float)Math.Sin(clock*7.3f):0;
            power=4.6f+1.1f*phase+2.1f*alarm+1.2f*ward+hurt*1.3f+flicker*6;
        }
        void Follow(Cue cue){
            bool dry=p.y-size>level,held=led;
            p=cue.p;size=cue.size;phase=cue.phase;v=new V();led=true;
            // It drags water with it both ways.
            if(held && dry!=(p.y-size>level)){Splash(new V(0,level,0),new V(),46,1.7f);Poke(0,0,.4f,.075f);}
        }
        void Release(Night s){
            led=false;size=Radius;
            if(s.result!=0)return;
            // Finished: settle from the plunge. Skipped: it is simply in the bucket.
            v=p.y<Rim?new V(0,-1,0):new V();
            p=new V(0,level-.12f,0);
        }
        void Body(Night s,float dt){
            // Read the water around the hull. The patch beneath it is the moon's own wake,
            // and floating on that would lift it a little further every step.
            float reach=Math.Min(size+.04f,wetRadius-.03f);
            float Beside(float x,float z){
                V q=new V(p.x+x*reach,0,p.z+z*reach);float d=q.Len,edge=wetRadius-.03f;
                if(d>edge)q=q*(edge/d);
                return Height(q.x,q.z);
            }
            float east=Beside(1,0),west=Beside(-1,0),north=Beside(0,1),south=Beside(0,-1);
            float gx=(east-west)/(2*reach),gz=(north-south)/(2*reach),swell=(east+west+north+south)*.25f;
            float room=Math.Max(.02f,Inner(Math.Min(Rim,p.y))-size-.015f);
            if(s.result!=0){
                // Win: hoisted by the spell. Loss: the forest lets it go.
                float r=s.result>0?s.rise:Sat(escape/5);
                escape+=dt;
                size=Radius*(1+2.1f*r);
                float y=level+.02f+r*r*(3-2*r)*12;
                p=new V(p.x*(1-dt*2),Ease(p.y,y,5,dt),p.z*(1-dt*2));
                Turn(new V(.1f,.5f,.05f),dt);
                return;
            }
            float restless=alarm*(1-ward);
            float bx=lean.x*room*(.35f+.65f*alarm),bz=lean.z*room*(.35f+.65f*alarm);
            // It tugs in pulses, as if on a string.
            float tug=.8f+.45f*(float)Math.Sin(clock*(1.1f+3.2f*restless));
            float ex=(bx*tug-p.x)*13-v.x*2.5f-gx*9.8f,ez=(bz*tug-p.z)*13-v.z*2.5f-gz*9.8f;
            float ride=level-.12f+.15f*restless+.13f*dread-.055f*ward+swell*.8f
                +.012f*(float)Math.Sin(clock*1.7f);
            v+=new V(ex,(ride-p.y)*42-v.y*5,ez)*dt;
            p+=v*dt;
            float d=p.Flat.Len;
            if(d>room){
                V n=p.Flat*(1/d);float hit=v.Dot(n);
                p=(n*room).Up(p.y);
                if(hit>0){
                    v+=n*(-1.45f*hit);
                    if(hit>.22f)Poke(n.x*wetRadius*.9f,n.z*wetRadius*.9f,.16f,-.10f*Math.Min(.5f,hit));
                }
            }
            // Roll with the drift, plus a slow turn of its own that quickens with the forest.
            Turn(new V(v.z,0,-v.x)*(1/size)+new V(.05f,.16f+.5f*restless,.03f),dt);
        }
        void Turn(V w,float dt){
            float a=w.Len*dt;if(a<1e-6f)return;
            V k=w.Unit;float c=(float)Math.Cos(a),q=(float)Math.Sin(a);
            V Spin(V u)=>u*c+Cross(k,u)*q+k*(k.Dot(u)*(1-c));
            ax=Spin(ax).Unit;ay=Spin(ay);ay=(ay-ax*ax.Dot(ay)).Unit;az=Cross(ax,ay);
        }
        static V Cross(V a,V b)=>new V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);

        void Events(Night s){
            if(s.hp<lastHp && s.result==0){
                float blow=lastHp-s.hp;
                // Gnawing is continuous. A bird's dive lands all at once.
                hurt=Math.Min(1,hurt+blow*.16f);
                if(blow>4){
                    V d=V.Aim(Rand(0,360));
                    v+=d*.9f+new V(0,1.1f,0);Poke(p.x,p.z,.3f,.07f);
                    Splash(p.Flat.Up(level),new V(),26,1.25f);
                }else if(rng.NextDouble()<.16){
                    // Whoever is at the rim rocks that side.
                    V d=lean.Len>.05f?lean.Unit:V.Aim(Rand(0,360));
                    v+=d*(-Rand(.15f,.4f))+new V(0,.2f,0);
                    Poke(d.x*.45f,d.z*.45f,.2f,Rand(.015f,.04f));
                    if(rng.NextDouble()<.35)Splash((d*.5f).Up(level),d,4,.95f);
                }
            }
            if(s.kills>lastKills){hurt=Math.Max(hurt,.12f);Poke(p.x,p.z,.22f,.018f);}
            int fired=Shots(s);
            if(fired!=shots){
                // Only magic loosed beside the bucket disturbs it.
                for(int i=0;i<s.count;i++){
                    V d=s.players[i].pos;
                    if(d.y>-1 && d.Len<4)Poke(d.Unit.x*.5f,d.Unit.z*.5f,.13f,.010f);
                }
                shots=fired;
            }
            lastHp=s.hp;lastKills=s.kills;
        }
        void Rain(Night s,float dt){
            if(s.Health<67 && s.result==0 && rng.NextDouble()<dt*(67-s.Health)*.16){
                // Split staves weep below the waterline.
                V d=V.Aim(((int)(rng.NextDouble()*16)+.5f)*22.5f);float y=Rand(.3f,level-.03f);
                if(drops.Count<90)drops.Add(new Drop{p=(d*(Inner(y)+.1f)).Up(y),v=d*.35f,born=clock});
            }
            for(int i=drops.Count-1;i>=0;i--){
                var q=drops[i];q.v+=new V(0,-9.8f*dt,0);q.p+=q.v*dt;
                bool inside=q.p.Flat.Len<wetRadius;
                if(inside && q.v.y<0 && q.p.y<level && q.p.y>level-.2f)Poke(q.p.x,q.p.z,.05f,.012f);
                else if(q.p.y>0 && clock-q.born<3){drops[i]=q;continue;}
                drops.RemoveAt(i);
            }
        }
        public void Update(Night s,float now,float dt,bool watched=true,Cue? cue=null){
            clock=now;splashed=false;
            if(s!=night)Reset(s);
            Listen(s,dt);
            if(cue.HasValue)Follow(cue.Value);
            else if(led)Release(s);
            float want=Level(s);
            if(Math.Abs(level-want)>.0005f){level=Ease(level,want,2,dt);Shore();}
            if(!watched){bank=0;lastHp=s.hp;lastKills=s.kills;shots=Shots(s);drops.Clear();}
            else{
                Events(s);
                if(rng.NextDouble()<dt*1.4*(1-ward)){          // A breeze and falling needles.
                    V d=V.Aim(Rand(0,360))*Rand(.1f,.6f);Poke(d.x,d.z,Rand(.05f,.09f),.006f);
                }
                Rain(s,dt);
            }
            bank=Math.Min(bank+dt,.1f);
            while(bank>=Step){
                bank-=Step;
                if(led)Turn(new V(.05f,.35f,.03f),Step);else Body(s,Step);
                if(watched){Displace(.32f);Waves();}
            }
            if(watched)Pack();
        }
        // Height, both slopes and curvature. Curvature focuses the caustics.
        void Pack(){
            for(int j=0;j<N;j++)for(int i=0;i<N;i++){
                int k=j*N+i,o=k*4;float c=h[k];
                float H(int di,int dj){
                    int a=i+di,b=j+dj;
                    return a<0||b<0||a>=N||b>=N||!wet[b*N+a]?c:h[b*N+a];
                }
                float l=H(-1,0),r=H(1,0),d=H(0,-1),u=H(0,1);
                float wide=H(-2,0)+H(2,0)+H(0,-2)+H(0,2)+H(-1,-1)+H(1,1)+H(-1,1)+H(1,-1);
                texels[o]=c;texels[o+1]=(r-l)/(2*Cell);texels[o+2]=(u-d)/(2*Cell);
                texels[o+3]=(wide-8*c)/(6*Cell*Cell);
            }
        }

        // ---- Baked relief: albedo, east and north slope, and the silver veins. ----
        static float Hash(int x,int y,int z){
            unchecked{
                uint n=(uint)(x*374761393+y*668265263+z*1440662683);
                n=(n^(n>>13))*1274126177u;return ((n^(n>>16))&0xffffff)/16777215f;
            }
        }
        static float Noise(V q){
            int x=(int)Math.Floor(q.x),y=(int)Math.Floor(q.y),z=(int)Math.Floor(q.z);
            float u=q.x-x,v=q.y-y,w=q.z-z;
            u*=u*(3-2*u);v*=v*(3-2*v);w*=w*(3-2*w);
            float L(float a,float b,float t)=>a+(b-a)*t;
            return L(L(L(Hash(x,y,z),Hash(x+1,y,z),u),L(Hash(x,y+1,z),Hash(x+1,y+1,z),u),v),
                L(L(Hash(x,y,z+1),Hash(x+1,y,z+1),u),L(Hash(x,y+1,z+1),Hash(x+1,y+1,z+1),u),v),w);
        }
        static float Fbm(V q,int n){
            float sum=0,a=.5f;
            for(int i=0;i<n;i++){sum+=a*Noise(q);q=q*2.03f+new V(7.1f,3.7f,5.3f);a*=.5f;}
            return sum;
        }
        public static byte[] Relief(int w,int hgt){
            var land=new float[w*hgt];var tone=new float[w*hgt];var vein=new float[w*hgt];
            var dirs=new V[w*hgt];
            for(int j=0;j<hgt;j++)for(int i=0;i<w;i++){
                double lon=(i+.5)/w*2*Math.PI-Math.PI,lat=(j+.5)/hgt*Math.PI-Math.PI/2;
                V d=new V((float)(Math.Cos(lat)*Math.Cos(lon)),(float)Math.Sin(lat),(float)(Math.Cos(lat)*Math.Sin(lon)));
                int k=j*w+i;dirs[k]=d;
                float rough=Fbm(d*5.5f+new V(20,20,20),5);
                float sea=Fbm(d*1.55f+new V(11.3f,4.2f,8.8f),4)+.10f*(rough-.5f);
                sea=Sat((sea-.475f)/.075f);sea=sea*sea*(3-2*sea);       // Dark basalt maria.
                land[k]=.10f*rough*(1-.72f*sea)-.018f*sea;
                tone[k]=.90f-.40f*sea+.26f*(rough-.5f);
                float ridge=Math.Abs(Fbm(d*2.6f+new V(3,31,17),4)-.47f);
                vein[k]=Sat(1-ridge/.0085f)*Sat((Noise(d*3.1f+new V(9,9,2))-.3f)*3);
            }
            var r=new Random(1969);
            for(int n=0;n<430;n++){
                float y=(float)r.NextDouble()*2-1,a=(float)(r.NextDouble()*Math.PI*2),q=(float)Math.Sqrt(1-y*y);
                V c=new V(q*(float)Math.Cos(a),y,q*(float)Math.Sin(a));
                float size=n<9?.17f+.13f*(float)r.NextDouble():.018f+.10f*(float)Math.Pow(r.NextDouble(),3.2);
                bool rays=n==2||n==5||n==40||n==77||n==120;
                float reach=size*(rays?5.5f:1.7f);
                double lat=Math.Asin(y),span=Math.Min(Math.PI,reach/Math.Max(.05,Math.Cos(Math.Min(1.56,Math.Abs(lat)+reach))));
                int j0=Math.Max(0,(int)((lat-reach+Math.PI/2)/Math.PI*hgt)),j1=Math.Min(hgt-1,(int)((lat+reach+Math.PI/2)/Math.PI*hgt)+1);
                int mid=(int)((Math.Atan2(c.z,c.x)+Math.PI)/(2*Math.PI)*w),wide=Math.Min(w/2,(int)(span/(2*Math.PI)*w)+2);
                V side=Math.Abs(c.y)<.9f?Cross(new V(0,1,0),c).Unit:Cross(new V(1,0,0),c).Unit,up=Cross(c,side);
                for(int j=j0;j<=j1;j++)for(int di=-wide;di<wide;di++){
                    int k=j*w+((mid+di)%w+w)%w;V d=dirs[k];
                    float dist=(d-c).Len/size;
                    if(dist>1.7f && !rays)continue;
                    float angle=(float)Math.Atan2(d.Dot(up),d.Dot(side));
                    dist*=1+.05f*(float)Math.Sin(angle*5+n);
                    float deep=size*(n<9?.17f:.30f);
                    if(dist<1){
                        float bowl=dist*dist;
                        land[k]+=deep*(Math.Max(bowl,.22f)-1+.35f*bowl);
                        tone[k]-=.12f*(1-bowl);
                        if(size>.075f && dist<.2f){land[k]+=deep*.45f*(1-dist*5);tone[k]+=.12f*(1-dist*5);}
                    }
                    float lip=Sat(1-Math.Abs(dist-1.03f)/.24f);
                    land[k]+=deep*.35f*lip*lip;tone[k]+=.13f*lip;
                    if(rays && dist>1){
                        float streak=(float)Math.Pow(.5+.5*Math.Sin(angle*9+3*Math.Sin(angle*4+n)),4);
                        tone[k]+=.30f*streak*Sat(1-(dist-1)/4.5f);
                    }
                }
            }
            var bytes=new byte[w*hgt*4];
            byte B(float t)=>(byte)(Sat(t)*255+.5f);
            for(int j=0;j<hgt;j++)for(int i=0;i<w;i++){
                int k=j*w+i,o=k*4;
                float lat=((j+.5f)/hgt-.5f)*(float)Math.PI,cos=Math.Max(.08f,(float)Math.Cos(lat));
                float east=(land[j*w+(i+1)%w]-land[j*w+(i+w-1)%w])/(4*(float)Math.PI/w*cos);
                float north=(land[Math.Min(hgt-1,j+1)*w+i]-land[Math.Max(0,j-1)*w+i])/(2*(float)Math.PI/hgt);
                bytes[o]=B(tone[k]);bytes[o+1]=B(.5f+east*.42f);bytes[o+2]=B(.5f+north*.42f);bytes[o+3]=B(vein[k]);
            }
            return bytes;
        }
    }
}
