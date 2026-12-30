using System;
using static System.Math;

namespace Pond {
    // The inside of the witches' house: its moving parts, lights and sounds, the pages and the telescope.
    // Night.touch counts how often each thing was used, so both witches see the same fire and doors.
    public abstract partial class View {
        static readonly Pose Home=Pose.At(House.At);
        readonly float[] ajar=new float[House.Fixtures],used=new float[House.Fixtures];
        readonly byte[] touched=new byte[House.Fixtures];
        float outside,spin,dance,stir,tune,crackle,purr;
        int foundPages;bool indoors,scoping;
        static bool Near(V p,float r)=>Abs(p.x-House.At.x)<r && Abs(p.z-House.At.z)<r && p.y>-2;
        static readonly int[] brewTint={0xa86be0,0x55d98a,0xff8a4a,0x4fb8e8,0xf06aa8},brewHue={2,Spores,0,4,2};
        static readonly string[] brewBead={"Spark","Puff","Ember","Wisp","Spark"};
        // A lullaby for one music box. Semitones above its lowest note, three to a bar.
        static readonly int[] lullaby={
            7,-1,12, 16,-1,14, 12,-1,9, 7,-1,-1, 9,-1,12, 11,-1,7, 9,-1,-1, 7,-1,-1,
            7,-1,12, 16,-1,19, 17,-1,14, 12,-1,-1, 9,12,16, 14,-1,11, 12,-1,-1, 0,-1,-1};

        void Dwell(Play app){
            indoors=app.s!=null && House.Inside(eye);scoping=app.scope;foundPages=app.found;
            if(app.s==null || !app.s.Hushed || app.s.result!=0)outside+=dt;
        }
        void Touched(Night s,bool fresh){
            Kindle(s,fresh);
            for(int i=0;i<House.Fixtures;i++){
                float want=s.On(i)?1:0;
                if(fresh){ajar[i]=want;used[i]=-99;touched[i]=s.touch[i];continue;}
                float pace=dt*(i==House.Door?2.1f:i==House.Shelf?.9f:i==House.Trunk?2:3);
                ajar[i]+=Max(-pace,Min(pace,want-ajar[i]));
                if(touched[i]==s.touch[i])continue;
                touched[i]=s.touch[i];used[i]=clock;
                V at=House.At+House.Things[i].p;bool on=s.On(i);
                switch(i){
                    case House.Door:Nearby(on?"door":"shut",at,.55f);break;
                    case House.Shelf:Nearby("latch",at,.4f,.8f);Nearby("door",at,.5f,.72f);break;
                    case House.Trunk:Nearby(on?"door":"shut",at,.4f,1.25f);break;
                    case House.Hearth:Nearby(on?"spell":"drop",at,.36f,.7f);break;
                    case House.Candles:Nearby(on?"strike":"page",at,.2f,on?1.3f:1.4f);break;
                    case House.Cauldron:Nearby("bubble",at,.5f,.9f+.05f*(s.touch[i]%5));break;
                    case House.Clock:for(int k=0;k<3;k++)Nearby("chime",at,.4f,.5f+.125f*k);break;
                    case House.Cat:Nearby("purr",at,.6f);purr=clock+2.4f;break;
                    case House.MusicBox:Nearby("latch",at,.24f,1.5f);tune=0;break;
                    case House.Orrery:Nearby("pulley",at,.2f,1.5f);break;
                    case House.Telescope:Nearby("latch",at,.25f,1.3f);break;
                }
            }
            if(s==title || eye.y< -5 || (eye-House.At).Len>20)return;
            float before=tune;
            if(s.On(House.MusicBox))tune+=dt/.27f;
            for(int n=(int)Ceiling(before);n<tune;n++){
                int note=lullaby[n%lullaby.Length];
                if(note>=0)Nearby("chime",House.At+House.Things[House.MusicBox].p,.34f,.75f*(float)Pow(2,note/12.0));
                if(n%6==0)Nearby("chime",House.At+House.Things[House.MusicBox].p,.17f,.5f);
            }
            if(!indoors)return;
            if(s.On(House.Hearth) && clock>crackle){crackle=clock+1.5f+1.1f*Waver(clock*3,13);Pop();Nearby("crackle",House.At+House.Things[House.Hearth].p,.42f,.9f+.2f*S(clock*13));}
            if(clock<used[House.Cat]+7 && clock>purr){purr=clock+2.4f;Nearby("purr",House.At+House.Things[House.Cat].p,.45f);}
        }

        void HouseLights(Night s){
            if(eye.y< -3 || !indoors && (eye-House.At).Len>26)return;
            void Lamp(float x,float y,float z,float reach,float size,int tint=0,int hue=0){
                V p=Home.Point(x,y,z);Illuminate(p,reach,tint==0?0xffc68a:tint);if(size>0)Halo(p,size,hue);
            }
            float wick=ajar[House.Candles];
            V fireTint=P(1,.44f,.150f),waxTint=P(1,.52f,.215f),lampTint=P(1,.60f,.29f);
            Burn(0,26f*blaze*(.35f+.65f*blaze)*glimmer,fireTint,.75f*blaze);
            Burn(1,1.5f*wick*(1+.09f*Waver(clock*5,14)+.05f*Waver(clock*13,15)),waxTint,1.1f*wick);
            Burn(2,1.5f,lampTint,1.2f);
            if(!indoors)return;
            Burn(3,.95f,lampTint,1);Burn(4,.95f,lampTint,1);Burn(5,1.7f,lampTint,1.2f);
            Burn(6,.75f*(1+.10f*Waver(clock*5.7f,16)),waxTint,.5f);
            Lamp(4.2f,1.76f,1,3.4f+.1f*Waver(clock*6,17),.5f);
            Lamp(-3.6f,2.62f,-.55f,1.9f+.08f*Waver(clock*6.6f,18),0);
            // Coals glow for a long while after the flames are gone.
            if(embers>.05f)Lamp(-3.75f,.95f,0,2.3f*embers,.5f*embers,0xd8431c);
            int brew=s.touch[House.Cauldron]%5;
            Lamp(-3.3f,1.6f,3.3f,2.7f,1.1f,brewTint[brew],brewHue[brew]);
            Lamp(-3.3f,.72f,3.3f,1.9f+.12f*Waver(clock*6,19),.6f,0xff7a35);
            if(ajar[House.Shelf]>.05f)Lamp(4.15f,1.55f,-4.1f,4.4f,.9f,0xcfe0ff,5);
        }

        void Homestead(Night s){
            movers.Clear();
            if(eye.y> -5)ChimneySmoke();
            if(eye.y< -5 || !Visible(House.At.Up(3),9))return;
            float swing=Smooth(ajar[House.Door])*98;
            Stamp("DoorL",Home.Move(-1.06f,House.Floor,4.9f).Spin(swing));
            Stamp("DoorR",Home.Move(1.06f,House.Floor,4.9f).Spin(-swing));
            // Seen through the doorway or from inside.
            if(!indoors && (ajar[House.Door]<=0 || film!=0 || eye.z<House.At.z+4) && !scoping)return;
            if(scoping)return;
            Stamp("Rooms",Home);Stamp("Parlour",Home);
            float t=clock;

            // Hearth and candles.
            Hearthfire();
            void Wick(float x,float y,float z,float k){
                if(k<=.02f)return;
                V p=Home.Point(x,y,z);Taper(p,.075f,k);Halo(p.Up(.06f),.30f*k);
            }
            for(int i=-1;i<=1;i++)Wick(-.95f+.1f*i,1.285f+(i==0?.3f:.2f),.35f,ajar[House.Candles]);
            Wick(2.5f,1.64f,4.2f,1);Wick(4.3f,1.65f,1,1);Wick(-3.75f,2.36f,-.55f,1);

            for(int i=0;i<6;i++){V d=V.Aim(i*60+20)*.21f;Taper(Home.Point(-3.3f+d.x,.60f,3.3f+d.z),.085f+.02f*S(i*2.4f),1);}

            // The pot changes its mind every time it is stirred.
            int brew=s.touch[House.Cauldron]%5;
            float since=t-used[House.Cauldron],busy=Sat(1.8f-since);
            stir+=dt*(14+300*busy);
            Stamp("Brew"+brew,Home.Move(-3.3f,1.33f,3.3f).Spin(stir*.4f));
            V rim=V.Aim(stir)*.2f;
            Solid("Ladle",Home.Move(-3.3f+rim.x,1.92f,3.3f+rim.z).Spin(stir).Tilt(16));
            for(int i=0;i<11;i++){
                float rise=(t*(.35f+.5f*busy)+i*.618f)%1;V d=V.Aim(i*137)*(.29f*(float)Sqrt((i*.377f)%1));
                Stamp(brewBead[brew],Home.Move(-3.3f+d.x,1.34f+(.10f+.9f*busy)*rise*rise,3.3f+d.z).Spin(i*50).Scale(.04f*S(rise*3.1416f)*(1+busy)));
            }

            // Bookcase, crooked book and trunk.
            var shelf=Home.Move(2.3f,0,-3.06f).Spin(-88*Smooth(ajar[House.Shelf]));
            Stamp("Bookcase",shelf);
            Stamp("Crookbook",shelf.Move(.30f,1.925f,-.16f).Tilt(30*S(3.1416f*Sat((t-used[House.Shelf])*1.6f))));
            Solid("Lid",Home.Move(2,House.Loft+.42f,-4.37f).Tilt(-108*Smooth(ajar[House.Trunk])));

            // The clock measures the night outside, and stops with it.
            float wake=Smooth((t-used[House.Clock])/1.9f)*360,night=s.time/Night.Finish*360;
            Stamp("HandH",Home.Move(.5f,2.32f,-4.004f).Roll(night+wake));
            Stamp("HandM",Home.Move(.5f,2.32f,-3.998f).Roll(night*12+wake*3));
            Stamp("Pendulum",Home.Move(.5f,2.02f,-4.2f).Roll(9*S(outside*3.1416f)+7*S(t*9)*Sat(1.4f-(t-used[House.Clock]))));

            // Thimble.
            float fond=Sat(7-(t-used[House.Cat]));bool up=fond>0;
            var cat=Home.Move(-3.2f,House.Floor,-1.75f).Spin(65);
            Solid("Basket",cat);
            var body=cat.Move(0,.07f,0);float breath=1+.025f*S(t*(up?2.6f:1.5f));
            Solid("CatBody",new Pose(body.p,body.x*breath,body.y*(1+2*(breath-1)),body.z*breath));
            V nape=body.Point(.05f,.16f+.10f*Smooth(fond*2),.17f);
            float faceYaw=65,facePitch=-8;
            if(up){V d=eye-nape;faceYaw+=Max(-60,Min(60,(d.Yaw-65+540)%360-180));facePitch=Max(-5,Min(40,d.Pitch*.6f));}
            var head=Pose.At(nape,faceYaw,facePitch).Roll(up?9*S(t*2.2f):0);
            Solid("CatHead",head);Stamp(up && S(t*1.3f)<.93f?"CatEyes":"CatNap",head);
            Solid("CatTail",body.Move(-.17f,.05f,-.08f).Spin(up?22*S(t*2.4f):5*S(t*.7f)));

            // Music box, orrery and telescope.
            dance+=dt*95*ajar[House.MusicBox];spin+=dt*150*ajar[House.Orrery];
            var stage=Home.Move(3,1.58f+.012f*Abs(S(dance*.05f)),4.2f).Spin(dance);
            Solid("Dancers",stage);
            if(ajar[House.MusicBox]>.5f)Halo(stage.Point(0,.24f,0),.42f);
            Solid("Globe",Home.Move(4.1f,1.4f,-.35f).Spin(-spin*.3f));
            var arm=Home.Move(4.1f,1.4f,-.35f).Spin(night+spin);
            Stamp("MoonArm",arm);Halo(arm.Point(.33f,.35f,0),.34f);
            Solid("Telescope",Home.Move(1.75f,House.Loft+1.22f,-2.25f).Spin(90).Tilt(-52));

            // A tin star over the hall for every page. Reading one lights it.
            for(int i=0;i<Lore.Pages.Length;i++){
                float a=i*137.5f;V hang=V.Aim(a)*(.35f+.10f*i);
                V p=Home.Point(hang.x*1.1f,4.75f+.32f*S(i*2.2f),1.45f+hang.z*.75f);bool lit=(foundPages&(1<<i))!=0;
                Beam("Cord",p.Up(.1f),P(p.x,6.7f-.584f*Abs(p.x-House.At.x),p.z),.005f);
                Stamp(lit?"Litstar":"Tinstar",Pose.At(p,20*S(t*.5f+i)+a).Scale(.2f));
                if(lit)Halo(p,.55f+.08f*S(t*2+i));
            }
            Papers(s);
        }
        void Papers(Night s){
            for(int i=0;i<House.Notes.Length;i++){
                var o=House.Notes[i];
                if(o.needs>=0 && ajar[o.needs]<.35f)continue;
                V p=Home.Point(o.p.x,o.p.y,o.p.z);
                Pose m;
                if(i==0)m=new Pose(p,P(1,0,0),P(0,0,-1),P(0,1,0));               // Pinned by the door
                else if(i==6)m=new Pose(p,P(-1,0,0),P(0,0,1),P(0,1,0));          // By the clock
                else if(i==3||i==7)m=new Pose(p,P(0,0,1),P(1,0,0),P(0,1,0));     // Propped against the west wall
                else m=Pose.At(p,new[]{0,90,200,0,170,-70,0,0,190,165,180,90}[i]);
                Stamp("Leaflet",m);
                if((foundPages&(1<<i))!=0)continue;
                V glint=p+m.y*.07f;
                Halo(glint,.30f+.05f*S(clock*2.6f+i),0);
                for(int j=0;j<3;j++){
                    float rise=(clock*.4f+j*.333f+i*.21f)%1;
                    Stamp("Glimmer",Pose.At(glint+V.Aim(j*120+clock*40)*.1f+P(0,.32f*rise,0),clock*90).Scale(.014f*S(rise*3.1416f)));
                }
            }
        }

        // Prompts near and inside the house. True when nothing else needs the witch's attention.
        bool AtHome(Play app,string use){
            var s=app.s;var p=s.players[app.me];
            int k=House.Target(s,p.Eye,app.dir);
            if(s.carrier==app.me && House.Inside(p.pos)){Key(790,504,app.pad.active?"B":Bound(Act.Drop),Cream);Caption(790,530,"Drop",17,Cream,true);}
            if(k>=0){
                bool page=k>=House.Pages;int n=k-House.Pages;
                V at=House.At+(page?House.Notes[n].p:House.Things[k].p);
                string label=page?(app.found&(1<<n))!=0?Lore.Pages[n].title:"Read":House.Verb(s,k);
                if(k==House.Door)at.y-=.35f;
                if(k==House.Cat)at.y+=.38f;
                Action(at.Up(page?.16f:.1f),use,label,page?Gold:Mint);
            }
            if(House.Inside(p.pos))Caption(26,684,"Pages   "+Count(app.found)+" / "+Lore.Pages.Length,17,app.found==Lore.All?Mint:Gold);
            else if(k<0 && (p.pos-House.At).Flat.Len<12 && p.pos.y>-1 && s.carrier!=app.me)Guide(Home.Point(0,3.3f,5.2f),"Home",Gold);
            return k>=0 || House.Inside(p.pos);
        }
        static int Count(int bits){int n=0;for(;bits!=0;bits&=bits-1)n++;return n;}
        float Width(string t,int size){float w=0;foreach(char ch in t)w+=widths[Max(0,Min(94,ch-32))]*size/60f;return w;}
        // Lays the text out in lines, and returns the height it took.
        float Prose(float x,float y,float wide,string body,int size,int color,bool draw){
            float top=y,step=size*1.28f;
            foreach(string para in body.Split('\n')){
                string line="";
                foreach(string word in para.Split(' ')){
                    string more=line==""?word:line+" "+word;
                    if(line!="" && Width(more,size)>wide){if(draw)Text(x,y,line,size,color);y+=step;line=word;}
                    else line=more;
                }
                if(draw)Text(x,y,line,size,color);
                y+=step+size*.42f;
            }
            return y-top-size*.42f;
        }
        void Reading(Play app){
            var page=Lore.Pages[app.page];bool pad=app.pad.active;
            const float wide=500;const int size=21;
            float text=Prose(0,0,wide,page.body,size,0,false),h=text+(page.sign==""?112:146);
            float slide=30*(1-Smooth(app.pageAge*5)),y=374-h/2+slide,x=576-wide/2;
            Sheet(x-44,y,wide+88,h);
            Text(576,y+26,page.title,30,0x7a2f2a,true);
            Rect(576-70,y+66,140,2,0xb88552);
            Prose(x,y+82,wide,page.body,size,0x33202b,true);
            if(page.sign!="")Text(x+wide-Width(page.sign,20),y+h-54,page.sign,20,0x7a2f2a);
            bool more=Count(app.found)>1;
            Caption(576,y+h+10,(pad?"A   Put it back":Bound(Act.Use)+"   Put it back")+(more?pad?"          D-pad left / right   Other pages":"          Left / right arrows   Other pages":""),17,Cream,true);
            Caption(576,y+h+33,"Pages   "+Count(app.found)+" / "+Lore.Pages.Length+(app.found==Lore.All?"     Every star is lit":""),16,app.found==Lore.All?Mint:Gold,true);
        }
        // Flat parchment with a worn edge.
        void Sheet(float x,float y,float w,float h){
            Rect(x+5,y+7,w,h,0x120c18);Rect(x,y,w,h,0x8a5f3f);Rect(x+2,y+2,w-4,h-4,0xd9b987);Rect(x+6,y+6,w-12,h-12,0xecd3a4);
            for(int i=0;i<26;i++){
                float u=Rand(i,3),v=Rand(i,8),r=2+3*Rand(i,5);
                if(i%2==0)Rect(x+6+u*(w-16),i%4==0?y+3:y+h-7,r*3,4,0xd9b987);
                else Rect(i%4==1?x+3:x+w-7,y+6+v*(h-16),4,r*3,0xd9b987);
            }
        }
        void Eyepiece(Play app){
            // A round view, cut from strips.
            const float r=318;const int rows=90;
            float top=360-hudHeight*.5f;
            Rect(-1500,Min(top,0)-10,4200,42-Min(top,0)+10,0x05030a);Rect(-1500,678,4200,60+Max(0,-top)+10,0x05030a);
            for(int i=0;i<rows;i++){
                float y=42+i*636f/rows,d=(i+.5f)/rows*2-1,half=r*(float)Sqrt(1-d*d);
                Rect(-1500,y,2076-half,636f/rows+1,0x05030a);Rect(576+half,y,2100,636f/rows+1,0x05030a);
                Rect(576-half,y,3,636f/rows+1,0x7a5a3a);Rect(573+half,y,3,636f/rows+1,0x7a5a3a);
            }
            Caption(576,686,(app.pad.active?"Right stick   Look          B   Step back":"Mouse   Look          "+Bound(Act.Use)+"   Step back"),17,Cream,true);
        }
    }
}
