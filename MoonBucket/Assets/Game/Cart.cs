using System;
using System.Collections.Generic;

namespace Pond {
    public abstract partial class View {
        // Build once alongside the folio meshes. Local +Z faces the mine entrance.
        void BuildCart(){
            var points=new List<V>();var normals=new List<V>();var colors=new List<uint>();
            void Save(string id){
                Keep(id,points.ToArray(),normals.ToArray(),colors.ToArray());
                points.Clear();normals.Clear();colors.Clear();
            }
            void Tri(V a,V b,V c,V outside,int color,bool lit=false){
                V u=b-a,v=c-a;
                V n=P(u.y*v.z-u.z*v.y,u.z*v.x-u.x*v.z,u.x*v.y-u.y*v.x).Unit;
                if(n.Dot(outside)<0){n=n*(-1);points.Add(a);points.Add(b);points.Add(c);}
                else {points.Add(a);points.Add(c);points.Add(b);}
                for(int i=0;i<3;i++){normals.Add(n);colors.Add(Pigment(color)|(lit?0x01000000u:0));}
            }
            void Quad(V a,V b,V c,V d,V outDir,int color){
                Tri(a,b,c,outDir,color);Tri(a,c,d,outDir,color);
            }
            void Box(float x,float y,float z,float w,float h,float d,int color,float flare=0){
                V center=P(x,y,z);
                V Corner(int i,int j,int k)=>center+P(i*(w+j*flare)*.5f,j*h*.5f,k*d*.5f);
                for(int side=-1;side<=1;side+=2){
                    Quad(Corner(side,-1,-1),Corner(side,1,-1),Corner(side,1,1),Corner(side,-1,1),P(side,0,0),color);
                    Quad(Corner(-1,side,-1),Corner(1,side,-1),Corner(1,side,1),Corner(-1,side,1),P(0,side,0),color);
                    Quad(Corner(-1,-1,side),Corner(1,-1,side),Corner(1,1,side),Corner(-1,1,side),P(0,0,side),color);
                }
            }
            void Disc(float x,float y,float z,float r,float depth,int color){
                V center=P(x,y,z),axis=P(0,0,depth*.5f);
                V Rim(int i)=>P(r*C(i*.523599f),r*S(i*.523599f),0);
                for(int i=0;i<12;i++){
                    V a=center+Rim(i),b=center+Rim(i+1);
                    Quad(a-axis,b-axis,b+axis,a+axis,Rim(i),color);
                    Tri(center+axis,a+axis,b+axis,axis,color);
                    Tri(center-axis,a-axis,b-axis,axis*(-1),color);
                }
            }
            const int iron=0x394058,steel=0x738199,brass=0xffbe59;
            Box(0,.31f,0,1.52f,.15f,.83f,iron);
            Box(0,.39f,0,1.38f,.1f,.86f,Wood);
            Box(0,.526f,0,1.35f,.18f,.76f,0x643829);
            int[] planks={0x9e5131,0xc47541,0xe49852};
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<3;i++){
                    Box(0,.49f+i*.15f,side*.414f,1.42f+i*.14f,.146f,.076f,planks[i],.07f);
                    Box(side*(.68f+i*.07f),.49f+i*.15f,0,.085f,.15f,.76f,planks[i]);
                }
                Box(0,.88f,side*.43f,1.87f,.085f,.112f,steel);
                Box(side*.88f,.88f,0,.11f,.085f,.8f,steel);
                Box(0,.423f,side*.45f,1.48f,.073f,.073f,iron);
                for(int j=-1;j<=1;j+=2){
                    float x=j*.52f;
                    Disc(x,.207f,side*.41f,.205f,.115f,iron);
                    Disc(x,.207f,side*.474f,.15f,.03f,steel);
                    Disc(x,.207f,side*.5f,.105f,.033f,Ink);
                    Disc(x,.207f,side*.524f,.06f,.035f,brass);
                    Box(x,.664f,side*.48f,.107f,.51f,.05f,iron);
                    for(int k=0;k<3;k++)Disc(x,.496f+k*.159f,side*.51f,.029f,.024f,brass);
                }
            }
            Disc(0,.65f,.46f,.18f,.04f,iron);
            Disc(0,.65f,.49f,.142f,.034f,brass);
            Disc(0,.65f,.51f,.108f,.02f,Ink);
            Quad(P(0,.74f,.526f),P(.066f,.65f,.526f),P(0,.56f,.526f),P(-.066f,.65f,.526f),P(0,0,1),Ore);
            Save("Cart");

            // Short, cut gems have flat bases so even loose stones sit on the planks.
            for(int g=0;g<CartGems.Length;g++){
                int tint=Rock.Colors[g];
                int Shade(float f)=>((int)((tint>>16)*f)<<16)|((int)(((tint>>8)&255)*f)<<8)|(int)((tint&255)*f);
                V Ring(int i,float radius,float y)=>P(C(i*1.047198f)*radius,y,S(i*1.047198f)*radius);
                for(int i=0;i<6;i++){
                    V a=Ring(i,1,.54f),b=Ring(i+1,1,.54f),tip=P(.13f,1.78f,-.12f);
                    V low=Ring(i,.68f,0),next=Ring(i+1,.68f,0);
                    Tri(a,b,tip,a,i==1?0xffefec:Shade(.7f+.14f*(i%3)),true);
                    Tri(low,a,b,a,Shade(.54f+.08f*(i%3)),true);
                    Tri(low,b,next,a,Shade(.39f+.08f*(i%3)),true);
                }
                Save(CartGems[g]);
            }
        }
        static readonly string[] CartGems={"CartBlue","CartViolet","CartGold","CartJade","CartIce","CartRuby"};
        // Quick Bank: stone heaped beside the shaft until the lift comes.
        void DrawPile(V at,int amount){
            if(amount<=0 || !Visible(at,2))return;
            for(int i=0;i<Math.Min(amount,30);i++){
                float ring=.12f*(float)Math.Sqrt(i%20);
                Stamp(CartGems[(i*5+1)%CartGems.Length],Pose.At(at+P(ring*C(i*2.4f),i<20?.01f:.16f,ring*S(i*2.4f)),i*137.5f).Scale(.13f+.03f*C(i*7)));
            }
            Halo(at.Up(.3f),1.5f+.15f*S(clock*3),2);
        }
        void DrawCart(V deck,int amount){
            if(!Visible(deck,3))return;
            V bin=deck+P(0,0,-1.19f);
            Stamp("Cart",Pose.At(bin));
            void Gem(int i,V p,float size,float stretch){
                var pose=Pose.At(p,i*137.5f).Scale(size);
                pose.y=pose.y*stretch+pose.x*(.31f*S(7*i+1));
                Stamp(CartGems[(i*5+1)%CartGems.Length],pose);
            }
            // Fill from the middle out. Keep existing stones fixed after every deposit.
            for(int i=0;i<Math.Min(amount,24);i++){
                int layer=i/10,k=i%10;
                int slot=k%5;
                int column=(slot+1)/2*(slot%2==0?-1:1);
                V p=bin+P(column*.285f+.034f*S(i*8),.616f+.205f*layer,
                    (k<5?.155f:-.155f)+.035f*C(i*5));
                Gem(i,p,.174f+.025f*C(i*7),1.53f+.24f*S(i*4));
            }
            for(int i=0;i<Math.Min(48,Math.Max(0,amount-18)*2);i++){
                float spread=Math.Min(1,.32f+i*.043f);
                float x=1.53f*S(i*2.4f)*spread,z=-.54f+((i*17)%47)/46f*2.15f*spread;
                Gem(i+24,deck+P(x,.012f,z),.108f+.046f*C(i*4),.81f+.23f*S(i));
            }
        }
    }
}
