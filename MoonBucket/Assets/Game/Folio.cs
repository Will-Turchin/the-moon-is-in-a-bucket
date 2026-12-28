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
        // Turn about its own upright.
        public Pose Spin(float deg){
            float a=(float)Cos(deg*PI/180),b=(float)Sin(deg*PI/180);
            return new Pose(p,x*a-z*b,y,z*a+x*b);
        }
        public static Pose Span(V a,V b,float r){
            V d=b-a;var t=At(a,d.Yaw,d.Pitch);
            return new Pose(a,t.x*r,t.y*r,d);
        }
    }

    public abstract partial class View {
        protected abstract void Upload(string id,V[] pos,V[] normals,uint[] color);
        protected abstract void Stamp(string id,Pose m);
        protected abstract void Light(V eye,float[] lamps,float[] moon);
        // Lunar surface texture (RGBA8), the live wave field (RGBA32F) and per-frame uniforms.
        protected abstract void Relief(byte[] rgba,int w,int h);
        protected abstract void Pool(float[] texels,int n,float[] uniforms);
        protected abstract void Layer(int pass);
        protected abstract void Blit(float u,float v,float w,float h,float x,float y,float width,float height,int tint);
        protected abstract void Cue(string id,float volume,float pitch=1,float pan=0);
        protected abstract void MixTrack(Track track,float volume,float? startAt,bool stop);
        protected readonly Score score=new Score();
        protected abstract void Atlas(byte[] data);
        readonly float[] widths=new float[95];
        static readonly string[] cavern={"Face","Scree","Bluff0","Bluff1","Ledge","Crown","Spires","Stalactites","Pillar","Rubble"};
        protected void Load(byte[] models,byte[] ui){
            using(var r=new BinaryReader(new MemoryStream(models))){
                while(r.BaseStream.Position<models.Length){
                    string name=r.ReadString();int n=r.ReadInt32();
                    var p=new V[n];var normal=new V[n];var colors=new uint[n];
                    V Read()=>P(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<n;i++){p[i]=Read();normal[i]=Read();colors[i]=r.ReadUInt32();}
                    // The wand's gem is drawn apart from its wood, so light can pass through it.
                    if(name=="Staff"){
                        var part=new List<int>[]{new List<int>(),new List<int>()};
                        for(int i=0;i<n;i++)part[colors[i]>>24==1?1:0].Add(i);
                        T[] Take<T>(T[] all,List<int> which)=>which.ConvertAll(i=>all[i]).ToArray();
                        Keep("StaffGem",Take(p,part[1]),Take(normal,part[1]),Array.ConvertAll(Take(colors,part[1]),c=>c&0xffffff|17u<<24));
                        p=Take(p,part[0]);normal=Take(normal,part[0]);colors=Take(colors,part[0]);n=p.Length;
                    }
                    Keep(name,p,normal,colors);
                    // Keep the authored facet shading and the shader's high-byte light tags.
                    // Crystal sets tint only what glows. Rock sets leave the glow alone.
                    void Variant(string id,int tint,bool crystal){
                        var painted=new uint[n];
                        for(int i=0;i<n;i++){
                            uint c=colors[i];
                            if(crystal!=(c>>24==1)){painted[i]=c;continue;}
                            float v=Max(c&255,Max((c>>8)&255,(c>>16)&255))/255f;
                            if(!crystal)v*=.86f+.14f*S(p[i].y*9+p[i].x*1.7f);
                            int Channel(int shift)=>(int)(((tint>>shift)&255)*v);
                            painted[i]=(c&0xff000000)|Pigment(Channel(16)<<16|Channel(8)<<8|Channel(0));
                        }
                        Keep(id,p,normal,painted);
                    }
                    if(name=="Amethyst")for(int gem=2;gem<Rock.Gems.Length;gem++)
                        Variant(Rock.Gems[gem],Rock.Colors[gem],true);
                    if(name=="Geode")for(int gem=0;gem<7;gem++)Variant(name+gem,Rock.Colors[gem],true);
                    if(Array.IndexOf(cavern,name)>=0){
                        Variant(name+2,0x86b9c6,false);
                        Variant(name+3,0xc98f8c,false);
                    }
                    if(name=="Pitprop" || name=="Tower"){
                        Variant(name+2,0xbcff72,true);
                        Variant(name+3,0xffa552,true);
                    }
                }
            }
            BuildCart();BuildBucket();
            SplitGrip(0);SplitGrip(1);
            Buffer.BlockCopy(ui,0,widths,0,380);
            var bytes=new byte[ui.Length-380];Buffer.BlockCopy(ui,380,bytes,0,bytes.Length);Atlas(bytes);
            for(int i=0;i<12+Rock.Colors.Length;i++){
                V a=P(-1,-1,0),b=P(-1,1,0),c=P(1,1,0),d=P(1,-1,0);
                uint[] palette={0x0280caff,0x02ff9d69,0x02ff61c9,0x03000000,0x02ffec83,0x02d0f5ff,0x04000000,0x05000000};
                uint k=i<8?palette[i]:i<8+Rock.Colors.Length?0x02000000|Pigment(Rock.Colors[i-8]):0u;
                string id="Veil"+i;
                if(i==8+Rock.Colors.Length){id="Aura";k=0x06ffffff;}
                if(i==9+Rock.Colors.Length){id="Beacon";k=0x07ffffff;}
                if(i==10+Rock.Colors.Length){id="Veil"+Spores;k=0x02000000|Pigment(0xa4ff2e);}
                if(i==11+Rock.Colors.Length){id="Smoke";k=0x10ffffff;}
                Upload(id,new[]{a,c,b,a,d,c},new[]{a,c,b,a,d,c},new[]{k,k,k,k,k,k});
            }
        }
        // Grip contains separate islands for the sleeve, stitching and fingers.
        // Grow from the cloth behind the wrist so no triangles are cut at the joint.
        void SplitGrip(int i){
            var mesh=library["Grip"+i];
            var p=mesh.p;
            var cloth=new HashSet<V>();
            foreach(var v in p)if(v.y<-.1f || v.z<-.145f)cloth.Add(v);
            int count;
            do{
                count=cloth.Count;
                for(int j=0;j<p.Length;j+=3){
                    if(!cloth.Contains(p[j]) && !cloth.Contains(p[j+1]) && !cloth.Contains(p[j+2]))continue;
                    cloth.Add(p[j]);cloth.Add(p[j+1]);cloth.Add(p[j+2]);
                }
            }while(count!=cloth.Count);
            var arm=new Clay();var fist=new Clay();
            for(int j=0;j<p.Length;j++){
                bool sleeve=cloth.Contains(p[j]);
                var part=sleeve?arm:fist;
                // Continue only the back rim beyond the camera crop. This
                // length is baked once, so the sleeve never stretches in motion.
                V v=p[j];
                if(sleeve && v.Dot(Motion.SleeveAxis)>.34f)v+=Motion.SleeveAxis*.57f;
                part.p.Add(v);part.n.Add(mesh.n[j]);part.c.Add(mesh.c[j]);
            }
            Fire("PickSleeve"+i,arm);Fire("Fist"+i,fist);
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
    }
}
