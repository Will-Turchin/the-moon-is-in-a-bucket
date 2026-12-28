using static System.Math;

namespace Pond {
    // Every researched upgrade bolts a part onto the thing it improves. Meshes come from Art/charms.py.
    public abstract partial class View {
        readonly float[] fitAt=new float[Night.TechNames.Length];
        // Parts wait for the research board to close, so nobody misses them snapping into place.
        void FitParts(Night s,bool fresh,bool notes){
            for(int i=0;i<fitAt.Length;i++){
                if(!s.HasTech(i))fitAt[i]=clock+.2f;
                else if(fresh)fitAt[i]=clock-5;
                else if(notes && fitAt[i]>clock)fitAt[i]=clock+.2f;
            }
        }
        // Zero until owned, then a quick overshoot that settles at one.
        float Fit(int i){
            float t=(clock-fitAt[i])/.6f;
            if(!active.HasTech(i) || t<=0)return 0;
            if(t>=1)return 1;
            t-=1;return Max(.01f,1+2.7f*t*t*t+1.7f*t*t);
        }
        bool Part(int tech,string id,Pose at,float flash=1){
            float f=Fit(tech);
            if(f<=0)return false;
            Stamp(id,at.Scale(f));
            float age=(clock-fitAt[tech])/1.1f;
            if(age<1)Halo(at.p,2.4f*flash*(1-age));
            return true;
        }
        // The research a part belongs to, by index into Night.TechNames.
        const int Wicker=0,Rooted=1,BroadArc=2,Quick=3,DeepWard=4,Vessel=5,Bag=6,QuickBank=7,Tempered=8,Sense=9,
            Counter=10,Gears=11,Bench=12,Warded=13,Store=14,Alarm=15,Moonsteel=16,Bore=17;

        void Staff(Pose hand){
            Stamp("Staff",hand);
            float size=hand.x.Len;
            glow.Add(new Prop{id="StaffGem",pose=hand,radius=size});
            var gem=hand.Move(0,.413f,.027f);
            if(Part(DeepWard,"StaffWard",gem.Tilt(16).Spin(clock*70),.2f*size))Halo(gem.p,.34f*size,4);
            if(Part(Vessel,"StaffVessel",hand,.2f*size))Halo(hand.Point(0,.655f,.03f),.24f*size,5);
        }
        void Pick(Pose hand,float swing,V holder){
            Stamp("Pick",hand);
            float size=hand.x.Len;
            if(Part(Tempered,"PickTempered",hand,.2f*size))
                for(int i=-1;i<=1;i+=2)Halo(hand.Point(.36f*i,.21f,.012f),(.15f+.14f*swing)*size,1);
            if(Part(Moonsteel,"PickMoon",hand,.2f*size))Halo(hand.Point(0,.50f,.02f),(.34f+.2f*swing)*size,5);
            var drill=hand.Move(0,.385f,.02f);
            if(Part(Bore,"PickBore",drill.Spin(clock*50+swing*720),.2f*size))Halo(drill.Point(0,.20f,0),(.17f+.2f*swing)*size,1);
            if(Part(Sense,"PickSense",hand,.2f*size)){
                // The glass shows the closest seam still standing.
                Rock near=null;float range=9;
                for(int i=0;i<active.rock.Length;i++){
                    Rock r=active.g.rocks[i];
                    if(active.rock[i]<=0 || r.ore==0 || Abs(r.Pos.y-holder.y)>4)continue;
                    float d=(r.Pos-holder).Flat.Len;if(d<range){range=d;near=r;}
                }
                var glass=hand.Move(-.128f,.166f,-.014f);
                if(near!=null){
                    Stamp(CartGems[Min(near.gem,CartGems.Length-1)],glass.Spin(clock*80).Scale(.023f*Fit(Sense)));
                    Halo(glass.p,.15f*size,8+near.gem);
                }
            }
        }
        // Parts fixed to a sling's stand turn with its aim.
        void SlingStand(Sentry seat){
            var foot=Pose.At(seat.pos,seat.heading);
            if(Part(BroadArc,"ArcRing",foot))for(int i=-1;i<=1;i++)
                Halo(seat.pos+V.Aim(seat.heading+57*i)*1.47f+P(0,.26f,0),.55f,4);
        }
        void SlingParts(Pose m,float cool){
            float size=m.x.Len;
            if(Part(BroadArc,"BowWide",m,size))for(int i=-1;i<=1;i+=2)Halo(m.Point(1.5f*i,.84f,.19f),.5f*size,4);
            Part(Bench,"BowBench",m,size);
            if(Part(Quick,"BowQuick",m,size)){
                float f=Fit(Quick);
                for(int i=-1;i<=1;i+=2){
                    Stamp("Cog",m.Move(.30f*i,.0f,-.47f).Roll(i*(clock*24+330*Max(0,cool))).Scale(.185f*f));
                    Stamp("Cog",m.Move(.50f*i,.21f,-.42f).Roll(-i*(clock*36+495*Max(0,cool))+15).Scale(.122f*f));
                }
            }
            for(int i=-1;i<=1;i+=2)Bell(m.Move(1.0f*i,-.10f,-.20f),i,size);
        }
        void Bell(Pose hook,int side,float flash){
            bool ringing=active.Moving;
            float swing=ringing?34*S(clock*11+side):4*S(clock*1.7f+side);
            if(Part(Alarm,"Bell",hook.Roll(swing),flash) && ringing)
                Halo(hook.Point(0,-.3f,0),(1.1f+.4f*S(clock*11))*hook.x.Len,1);
        }
        void GateParts(Night s,int k,Pose wattle){
            V pad=s.g.pads[k];var post=Pose.At(pad);
            Part(Rooted,"GateRoots",post,1.6f);
            if(Part(Store,"GateStore",post,1.6f))Halo(pad+P(2.12f,.68f,-.1f),1.1f,2);
            if(s.gates[k]<=0)return;
            Part(Wicker,"GateIron",wattle,1.6f);
            if(Part(Warded,"GateRunes",wattle,1.6f))for(int i=-1;i<=1;i+=2)
                Halo(wattle.Point(.93f*i,.75f,0),s.ward>0?2.3f+.35f*S(clock*4+i):1.0f,4);
            // Motes climb the wicker while it knits back together.
            if(s.Mending(k) && Fit(Warded)>0)for(int i=0;i<12;i++){
                float rise=(clock*.55f+i*.37f)%1;
                var p=wattle.Point(-1.32f+.24f*i,.15f+1.75f*rise,i%2==0?.42f:-.42f);
                Stamp("Wisp",Pose.At(p).Scale(.12f*S(rise*3.141593f)));
                Halo(p,.8f*S(rise*3.141593f),4);
            }
        }
        // Each ward upgrade adds another turning ring of light about the bucket.
        void WardRings(float t){
            void Ring(int count,float radius,float height,float speed,string id,int hue,float size){
                for(int i=0;i<count;i++){
                    var p=V.Aim(i*360f/count+t*speed)*radius;
                    Stamp(id,Pose.At(p.Up(height+.16f*S(i*.8f+3*t))).Scale(size));
                    Halo(p.Up(height),size*6.2f,hue);
                }
            }
            if(Fit(DeepWard)>0)Ring(22,1.75f,1.95f,-52,"Wisp",4,.15f);
            if(Fit(Vessel)>0)Ring(14,1.05f,2.85f,84,"Glimmer",5,.17f);
        }
        void WinchParts(Night s){
            var axle=Grove.Winch.Up(1.22f);
            // The cogs face along the axle.
            Pose Side(V p)=>new Pose(p,P(0,0,-1),P(0,1,0),P(1,0,0));
            float turn=s.lift*139;
            if(!Part(Gears,"Cog",Side(axle+P(-.86f,0,0)).Roll(-turn).Scale(.72f)))return;
            float f=Fit(Gears);
            Stamp("Cog",Side(axle+P(-.86f,-.50f,-.93f)).Roll(turn*2.12f+15).Scale(.34f*f));
            Stamp("Cog",Side(axle+P(-.86f,.62f,.80f)).Roll(turn*2.4f+8).Scale(.30f*f));
            if(s.cranking)Halo(axle+P(-.9f,0,0),1.8f);
        }
        void LiftParts(Night s,V deck){
            if(Part(QuickBank,"DeckBank",Pose.At(deck)))for(int i=0;i<4;i++)
                Halo(deck+P(i%2==0?1.42f:-1.42f,.36f,i<2?1.42f:-1.42f),.8f,2);
            if(Part(Homing,"DeckHoming",Pose.At(deck))){
                float call=s.Returning?1+.6f*S(clock*9):.7f;
                for(int i=-1;i<=1;i+=2)Halo(deck+P(1.8f*i,1.46f,-1.8f),1.5f*call,4);
                if(s.Returning)Halo(deck.Up(.2f),2.2f*call,4);
            }
            int level=Grove.Level(eye.y);float floor=level*Grove.Depth;
            V landing=Grove.Dock.Up(floor);
            float away=Sat(Abs(s.lift-floor)/Abs(Grove.Depth));
            for(int i=-1;i<=1;i+=2){
                // Above ground they hang beside the derrick, below in the open mouth of the shaft.
                V at=landing+(level==0?P(2.42f*i,0,-1.25f):P(1.72f*i,0,2.45f)),yoke=at.Up(1.62f+2.2f*away);
                if(Part(Counter,"Weight",Pose.At(yoke)))Beam("Cord",yoke,at.Up(4.3f),.04f);
            }
            if(level==0)Bell(Pose.At(Grove.Dock+P(0,4.08f,2.02f)).Scale(1.8f),0,1);
        }
        const int Homing=Night.Homing;
        void Turnip(Pose at){
            Stamp("Turnip",at);
            float size=at.x.Len;
            if(Part(DeepWard,"TurnipWard",at.Spin(clock*30),size))Halo(at.Point(0,.1f,0),(size<.5f?1.1f:2.3f)*size,4);
            if(Part(Vessel,"TurnipVessel",at,size))Halo(at.Point(0,-.93f,0),.8f*size,4);
        }
        void Satchel(Pose at,int load,float flash){
            if(!Part(Bag,"Satchel",at,flash))return;
            for(int i=0;i<Min(load,18);i+=2)
                Stamp(CartGems[(i*5+1)%CartGems.Length],at.Move(.115f*S(i*2.4f),.17f+.004f*i,.03f+.035f*C(i*2.4f)).Spin(i*70).Scale(.042f));
        }
    }
}
