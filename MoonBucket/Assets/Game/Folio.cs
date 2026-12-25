using System;
using System.IO;
using System.Collections.Generic;
using static System.Math;

namespace Pond {
    public struct Pose {
        public V p,x,y,z;
        public Pose(V p,V x,V y,V z){this.p=p;this.x=x;this.y=y;this.z=z;}
        public static Pose At(V p,float yaw=0,float pitch=0){
            return new Pose(p,V.Aim(yaw+90),V.Aim(yaw,pitch+90),V.Aim(yaw,pitch));
        }
        public V Point(float a,float b,float c)=>p+x*a+y*b+z*c;
        public Pose Move(float a,float b,float c)=>new Pose(Point(a,b,c),x,y,z);
        public Pose Scale(float s)=>new Pose(p,x*s,y*s,z*s);
        public Pose Roll(float deg){
            float a=(float)Cos(deg*PI/180),b=(float)Sin(deg*PI/180);
            return new Pose(p,x*a+y*b,y*a-x*b,z);
        }
        public Pose Tilt(float deg){
            float a=(float)Cos(deg*PI/180),b=(float)Sin(deg*PI/180);
            return new Pose(p,x,y*a+z*b,z*a-y*b);
        }
        public static Pose Span(V a,V b,float r){
            V d=b-a;var t=At(a,d.Yaw,d.Pitch);
            return new Pose(a,t.x*r,t.y*r,d);
        }
    }

    public abstract partial class View {
        protected abstract void Upload(string id,V[] pos,V[] normals,uint[] color);
        protected abstract void Stamp(string id,Pose m);
        protected abstract void Light(V eye,float[] lamps);
        protected abstract void Layer(int pass);
        protected abstract void Blit(float u,float v,float w,float h,float x,float y,float width,float height,int tint);
        protected abstract void Cue(string id,float volume,float pitch=1,float pan=0);
        protected abstract void MixTrack(Track track,float volume,float? startAt,bool stop);
        protected readonly Score score=new Score();
        protected abstract void Atlas(byte[] data);
        readonly float[] widths=new float[95];
        protected void Load(byte[] models,byte[] ui){
            using(var r=new BinaryReader(new MemoryStream(models))){
                while(r.BaseStream.Position<models.Length){
                    string name=r.ReadString();int n=r.ReadInt32();
                    var p=new V[n];var normal=new V[n];var colors=new uint[n];
                    V Read()=>P(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<n;i++){p[i]=Read();normal[i]=Read();colors[i]=r.ReadUInt32();}
                    Upload(name,p,normal,colors);
                    // Keep the authored facet shading and the shader's high-byte light tags.
                    void Variant(string id,int tint,bool crystal){
                        var painted=new uint[n];
                        for(int i=0;i<n;i++){
                            uint c=colors[i];
                            float v=Max(c&255,Max((c>>8)&255,(c>>16)&255))/255f;
                            if(!crystal)v*=.86f+.14f*S(p[i].y*9+p[i].x*1.7f);
                            int Channel(int shift)=>(int)(((tint>>shift)&255)*v);
                            painted[i]=(c&0xff000000)|Pigment(Channel(16)<<16|Channel(8)<<8|Channel(0));
                        }
                        Upload(id,p,normal,painted);
                    }
                    if(name=="Amethyst")for(int gem=2;gem<Rock.Gems.Length;gem++)
                        Variant(Rock.Gems[gem],Rock.Colors[gem],true);
                    if(name=="Face" || name=="Vault" || name=="Scree"){
                        Variant(name+2,0x81d7ca,false);
                        Variant(name+3,0xe68a77,false);
                    }
                }
            }
            BuildCart();
            Buffer.BlockCopy(ui,0,widths,0,380);
            var bytes=new byte[ui.Length-380];Buffer.BlockCopy(ui,380,bytes,0,bytes.Length);Atlas(bytes);
            for(int i=0;i<8+Rock.Colors.Length;i++){
                V a=P(-1,-1,0),b=P(-1,1,0),c=P(1,1,0),d=P(1,-1,0);
                uint[] palette={0x0280caff,0x02ff9d69,0x02ff61c9,0x03000000,0x02ffec83,0x02d0f5ff,0x04000000,0x05000000};
                uint k=i<8?palette[i]:0x02000000|Pigment(Rock.Colors[i-8]);
                Upload("Veil"+i,new[]{a,c,b,a,d,c},new[]{a,c,b,a,d,c},new[]{k,k,k,k,k,k});
            }
        }
        void Rect(float x,float y,float w,float h,int c)=>Blit(2000,1000,1,1,x,y,w,h,c);
        void Text(float x,float y,string text,int size,int c,bool center=false){
            float s=size/60f;
            int Index(char ch)=>Max(0,Min(94,ch-32));
            if(center)foreach(char ch in text)x-=widths[Index(ch)]*s*.5f;
            foreach(char ch in text){
                int i=Index(ch);
                if(i!=0)Blit(i%24*80,i/24*96,80,96,x-5*s,y-10*s,80*s,96*s,c);
                x+=widths[i]*s;
            }
        }
        void Paper(float x,float y,float w,float h,bool light=true){
            float v=light?400:530,hh=light?128:160,e=Min(29,h*.43f);
            Blit(0,v,52,hh,x,y,e,h,0xffffff);
            Blit(52,v,664,hh,x+e,y,w-2*e,h,0xffffff);
            Blit(716,v,52,hh,x+w-e,y,e,h,0xffffff);
        }
        static uint Pigment(int c)=> (uint)((c>>16)|(c&0xff00)|((c&255)<<16));
        void Ground(Grove g,int level){
            bool mine=level>0;
            var vs=new List<V>();var ns=new List<V>();var cs=new List<uint>();
            var rng=new Random(g.seed);
            float H()=>((float)rng.NextDouble()-.5f)*.085f;
            V Vertex(int x,int z){
                float h=mine?Grove.Depth*level-.034f:-.04f;
                float outside=mine?0:Max(0,Max(Abs(x)-18,Max(z-33,-12-z)));
                return P(x,h+H()+outside*(.25f+.19f*S(x*.31f+z*.22f)),z);
            }
            int minX=mine?-32:-42,maxX=-minX,minZ=mine?-12:-32,maxZ=mine?42:59;
            V[,] points=new V[maxX-minX+1,maxZ-minZ+1];
            for(int x=minX;x<=maxX;x++)for(int z=minZ;z<=maxZ;z++)points[x-minX,z-minZ]=Vertex(x,z);
            for(int x=minX;x<maxX;x++)for(int z=minZ;z<maxZ;z++){
                if(level<Grove.Levels && x>=-2 && x<2 && z>=-12 && z< -8)continue;
                int i=x-minX,j=z-minZ;
                V a=points[i,j],b=points[i,j+1],c=points[i+1,j+1],d=points[i+1,j];
                foreach(var q in new[]{a,c,b,a,d,c}){
                    float lane=Abs(q.x-g.Path(q.x<0?0:1,Max(0,q.z)).x);
                    float road=Min(lane-1.6f, q.z<2?Abs(q.x)-2.86f:100);
                    if(q.z<0)road=Min(road,Abs(q.z-.32f*q.x)-1.2f);
                    float mix=mine?0:Max(0,Min(1,road+.48f+.51f*S(q.z*2+q.x)));
                    float k=.96f+.11f*S(q.z*1.17f+q.x)+.077f*S(q.x*1.3f-q.z)+H()*1.37f;
                    if(!mine)k*=.84f+.16f*S(.51f*q.x+.39f*q.z);
                    int r=(int)((mine?114:147-58*mix)*k),green=(int)((mine?84:106-5*mix)*k),blue=(int)((mine?96:86-24*mix)*k);
                    if(level==2){r=(int)(66*k);green=(int)(119*k);blue=(int)(111*k);}
                    if(level==3){r=(int)(123*k);green=(int)(68*k);blue=(int)(56*k);}
                    vs.Add(q);ns.Add(P(0,1,0));cs.Add(Pigment(r<<16|green<<8|blue));
                }
            }
            Upload(mine?"Shale"+level:"Loam",vs.ToArray(),ns.ToArray(),cs.ToArray());
        }
    }
}
