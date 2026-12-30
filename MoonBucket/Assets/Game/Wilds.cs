using System;
using System.Collections.Generic;

namespace Pond {
    // The lie of the land around the clearing. Collision and scenery read the same plan, and
    // both players derive it from the seed, so nothing here crosses the network.
    public sealed class Wilds {
        public struct Thing {public string id;public V p;public float yaw,scale,solid,radius;}
        public struct Glow {public V p;public float yaw;}
        // The walkable clearing is a rounded shape about 52 by 62 metres.
        public const float HalfX=26,North=40,South=-21;
        public static readonly V Pond=new V(-21,0,5),Ring=new V(20.5f,0,5);
        public const float PondSize=3.9f,Valley=-15;
        public readonly List<Thing> things=new List<Thing>();
        public readonly List<Glow> lamps=new List<Glow>();
        readonly List<V> trunks=new List<V>();          // y holds the radius.
        readonly Grove g;
        static float Pow4(float x){x*=x;return x*x;}
        static float Sat(float t)=>Math.Min(1,Math.Max(0,t));
        static float Smooth(float t){t=Sat(t);return t*t*(3-2*t);}
        // One at the edge of the walkable ground.
        public static float Edge(V p){
            const float mid=9.5f;
            return Pow4(p.x/HalfX)+Pow4((p.z-mid)/(p.z>mid?North-mid:mid-South));
        }
        // Roughly how many metres beyond the edge.
        public static float Beyond(V p){
            float k=(float)Math.Pow(Edge(p),.25);
            return k<=1?0:(1-1/k)*(p-new V(0,p.y,9.5f)).Flat.Len;
        }
        static float Wave(float x,float z)=>(float)(Math.Sin(x*.13+z*.07)+Math.Sin(z*.17-x*.05+1.3)+.6*Math.Sin(x*.31+z*.23+2)+.5*Math.Sin(z*.41-x*.29))*.32f;
        // Level where witches walk. Hills climb on three sides and the south falls away to a lake.
        public static float Height(float x,float z){
            var p=new V(x,0,z);
            float d=Beyond(p);
            if(d<=0){
                float bowl=(p-Pond).Len;
                return bowl<PondSize+.3f?-.75f*Smooth((PondSize+.3f-bowl)/1.5f):0;
            }
            float south=Smooth((-z-13+Math.Abs(x)*.16f)/11);
            float far=Math.Max(0,(float)Math.Sqrt(x*x+(z-9)*(z-9))-92);
            float rise=.20f*d+(1.6f+.05f*d)*Wave(x,z)*Sat(d/7);
            // Lanes keep climbing through a pass between the hills.
            float pass=(float)Math.Exp(-Math.Pow((Math.Abs(x)-13-.35f*Math.Max(0,z-28))/6,2))*Sat((z-20)/12);
            rise*=1-.72f*pass;
            float fall=Math.Max(Valley-1.5f,-.62f*d+.9f*Wave(x*1.7f,z*1.7f)*Sat(d/6));
            float peaks=far<=0?0:Smooth(far/75)*(30+17*Wave(x*.62f,z*.62f)+9*Math.Abs(Wave(z*1.3f,x*1.3f)));
            // North, a ridge crosses both lanes. The hollow behind it hides the lairs.
            if(z>36){
                float wide=1-Smooth((Math.Abs(x)-46)/14);
                rise*=1-.88f*wide*Smooth((z-55)/19)*(1-Smooth((z-77)/12));
                rise+=6.4f*wide*(float)Math.Exp(-Math.Pow((z-57)/8.5,2));
            }
            return rise+(fall-rise)*south+peaks;
        }
        public bool Blocked(V p){
            if(Edge(p)>1)return true;
            foreach(V t in trunks){
                float x=p.x-t.x,z=p.z-t.z;
                if(x*x+z*z<t.y*t.y)return true;
            }
            return false;
        }
        float LaneGap(V p){
            if(p.z>Pest.Edge)return g.Astray(p.x,p.z);
            float best=99;
            for(int l=0;l<2;l++)for(int k=0;k<2;k++)
                best=Math.Min(best,Math.Abs(p.x-g.Path(l,Math.Max(0,p.z),k==1).x));
            return p.z<0?99:best;
        }
        public Wilds(Grove grove){
            g=grove;
            var r=new Random(g.seed^0x5eed);
            float R(float a,float b)=>a+(b-a)*(float)r.NextDouble();
            V On(V p)=>new V(p.x,Height(p.x,p.z),p.z);
            void Add(string id,V p,float yaw,float scale,float radius,float solid=0){
                things.Add(new Thing{id=id,p=On(p),yaw=yaw,scale=scale,radius=radius*scale,solid=solid});
                if(solid>0)trunks.Add(new V(p.x,solid,p.z));
            }
            void Feet(V p,float yaw,float scale){
                for(int s=-1;s<=1;s+=2){
                    V foot=p+V.Aim(yaw+90)*(5*scale*s);
                    trunks.Add(new V(foot.x,1.25f*scale,foot.z));
                }
            }
            void Arch(V p,float yaw,float scale){
                Add("Briar",p,yaw,scale,9);Feet(p,yaw,scale);
            }
            void Lantern(V p,float yaw){lamps.Add(new Glow{p=On(p),yaw=yaw});}

            for(int l=0;l<2;l++){
                int side=l*2-1;
                Arch(g.Path(l,29),side*20,1.24f);
                // More arches further along, where the lane swings away and where it tops the ridge.
                foreach(float z in new[]{45f,59f}){
                    V far=g.Path(l,z);Add("Briar",far,(g.Path(l,z+.5f)-far).Yaw,1.35f,9);
                }
                // The west arch stands clear of the house.
                Arch(new V(side*17,0,l==0?7.4f:4),90,l==0?1.15f:1.30f);
                Lantern(g.Path(l,12)+new V(2.7f*side,0,0),l*180);
                Lantern(g.Path(l,25)+new V(-2.95f*side,0,0),180+l*180);
                // The last lamp stands short of the ridge. Beyond it the lane is dark.
                Lantern(g.Path(l,36)+new V(2.6f*side,0,0),l*180);
                Lantern(g.Path(l,48)+new V(-1.6f*side,0,2.2f),180+l*180);
            }
            Arch(new V(0,0,30),4,1.36f);
            Lantern(new V(-7,0,-2.9f),38);Lantern(new V(6.71f,0,-5.99f),175);
            Lantern(new V(1.9f,0,12.4f),13);Lantern(new V(0,0,21),140);
            Lantern(new V(-16.6f,0,-.2f),20);Lantern(new V(15.2f,0,8.7f),200);
            Lantern(new V(5.4f,0,-17.6f),90);Lantern(new V(-6.2f,0,-17.2f),90);

            // West: a spring-fed pond.
            trunks.Add(new V(Pond.x,PondSize-.35f,Pond.z));
            for(int i=0;i<11;i++){
                float a=i*32.7f+R(-7,7);V p=Pond+V.Aim(a)*(PondSize+R(.1f,.5f));
                if(i%4==1)continue;
                Add("Boulder"+i%3,p,R(0,360),R(.38f,.72f),2);
            }
            for(int i=0;i<13;i++)Add("Reeds",Pond+V.Aim(190+i*13)*(PondSize-R(.2f,.9f)),R(0,360),R(.8f,1.2f),2);
            foreach(var c in new[]{new V(-26.6f,0,6.6f),new V(-27.6f,0,4.4f),new V(-26.9f,0,2.3f)})
                Add("Boulder0",c,R(0,360),R(2.3f,3),2);
            // East: a ring of standing stones that remember the moon.
            Add("Altar",Ring,0,1,3,1.25f);
            for(int i=0;i<7;i++){
                float a=i*51.43f+25;V p=Ring+V.Aim(a)*4.25f;
                Add("Menhir"+i%2,p,a,R(.92f,1.14f),4,.62f);
            }
            // South: a worked yard, then the overlook.
            Add("Woodpile",new V(8.4f,0,-14.4f),28,1,3,1.1f);
            Add("Tub",new V(-4.2f,0,-13.2f),57,1,2,.85f);
            Add("Tub",new V(-6.05f,0,-14.4f),57,.95f,2,.85f);
            for(int i=-5;i<=5;i++){
                float x=i*3.25f;V p=new V(x,0,-20.4f+.0055f*x*x);
                if(i==0)continue;
                Add("Fence",p,.6f*x,1,3);
            }
            Add("Log",new V(12.5f,0,-13.2f),-32,1.1f,4,.6f);trunks.Add(new V(11.4f,.6f,-12.5f));trunks.Add(new V(13.6f,.6f,-13.9f));
            Add("Log",new V(-22.4f,0,20.5f),70,1.15f,4,.6f);trunks.Add(new V(-22,.65f,21.8f));trunks.Add(new V(-22.8f,.65f,19.2f));

            bool Free(V p,float room){
                if((p-Pond).Len<PondSize+room+1||(p-Ring).Len<5.2f+room||LaneGap(p)<3+room)return false;
                if(p.x< -6&&p.x> -20.5f-room&&p.z< -1&&p.z> -15-room)return false;
                foreach(V t in trunks){V d=new V(p.x-t.x,0,p.z-t.z);if(d.Len<t.y+room)return false;}
                return true;
            }
            // Old trees stand inside the edge, close enough to walk among.
            for(int i=0,n=0;i<400&&n<15;i++){
                V p=new V(R(-25,25),0,R(-17,39));
                if(Edge(p)>.86f||Math.Abs(p.x)<18.3f&&p.z<33||p.z< -8||!Free(p,2.2f))continue;
                float h=R(.9f,1.25f);
                Add("Fir"+(n++%2),p,R(0,360),h,14,.78f*h);
            }
            V[] elders={new V(-25.3f,0,-4.5f),new V(25.4f,0,-3.2f),new V(26.6f,0,18),new V(-27.2f,0,16),new V(-10.5f,0,41.2f),new V(10.8f,0,41.5f)};
            foreach(V p in elders)Add("FirElder",p,R(0,360),R(.95f,1.2f),14,1.7f);
            // The nearest rank of the forest, thin to the south so the valley shows.
            for(int i=0,n=0;i<900&&n<92;i++){
                float a=R(0,6.2832f);V p=new V(48*(float)Math.Sin(a),0,9.5f+52*(float)Math.Cos(a))*R(.5f,1);
                float d=Beyond(p);
                if(d<2||d>27||LaneGap(p)<(p.z>Pest.Edge?5:3.4f))continue;
                if(p.z< -12&&Math.Abs(p.x)<22-.35f*(p.z+12))continue;
                bool crowded=false;
                foreach(var o in things)if(o.id.StartsWith("Fir")&&(o.p-p).Flat.Len<4.1f){crowded=true;break;}
                if(crowded)continue;
                Add("Fir"+(n++%3),p,R(0,360),R(.72f,1.32f),14);
            }
            // Undergrowth marks the edge instead of a wall.
            for(int i=0;i<150;i++){
                float a=i*.04189f;V dir=new V((float)Math.Sin(a),0,(float)Math.Cos(a)),p=default;
                for(float d=14;d<40;d+=.25f){p=new V(0,0,9.5f)+dir*d;if(Edge(p)>1)break;}
                p+=dir*R(.4f,1.5f);
                bool overlook=p.z< -16;
                if(p.z>30&&LaneGap(p)<2.4f)continue;
                if(overlook&&Math.Abs(p.x)<15)continue;
                if(i%3==0&&!overlook)Add("Crag",p,R(0,360),R(.8f,1.5f),3);
                else if(i%3==1)Add("Boulder"+r.Next(3),p,R(0,360),R(.5f,overlook?.7f:1.3f),2);
                Add(i%4==0?"Fernlet":"Fern",p+dir*R(-.7f,.4f),R(0,360),R(.9f,1.7f),2);
            }
        }
    }
}
