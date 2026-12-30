using System;
using System.Collections.Generic;

namespace Pond
{
    // Layout and wording for the research tree. Night owns the rules, costs and prerequisites.
    public static class ResearchBoard
    {
        public const float Width=232,Height=56,Pitch=75,Top=180;
        public const float BuyX=874,BuyY=608,BuyW=238,BuyH=44;
        const float Left=30,Step=290,PriceX=172,PriceY=28,PriceW=56,PriceH=24;
        // Top to bottom in each column. Upgrades sit beside what they need, so only one line crosses others.
        static readonly int[][] columns={
            new[]{6,0,4,8,2,10},new[]{7,1,5,9,3,11,Night.Homing},new[]{14,13,16,12,15,17}};
        static readonly float[][] rows={
            new[]{0,1,2,3,4,5.5f},new[]{0f,1,2,3,4,5,6},new[]{.5f,1.5f,2.5f,3.5f,4.5f,5.5f}};
        // What fits on a card, then the figure that changes: label, before, after.
        public static readonly string[] Brief={
            "Gate wear -70%","Stump wear -45%","Arc x3, bolts fork","Sling fire +35%","Ward lasts 39s","Ward lasts 52s",
            "Bag holds 18","Bank from 10m","Ore x2, opens B2","Map shows gems","Lift time -22%","Crank time -32%",
            "Your shots +30%","Ward mends gates","Gate loss pays 3","Lift boosts slings","Gems ward for 4s","Opens floor B3","Lift comes back"};
        public static readonly string[][] Change={
            new[]{"Damage to gates","100%","30%"},new[]{"Stump damage to gates","100%","55%"},
            new[]{"Sling arc, degrees","38","114"},new[]{"Aimed sling reload","0.46s","0.34s"},
            new[]{"Turnip ward","26s","39s"},new[]{"Turnip ward","39s","52s"},
            new[]{"Bag size","12","18"},new[]{"Deposit from","2.7m","10m"},
            new[]{"Pick power on ore","1","2"},new[]{"Mine map","Plain","Gem values"},
            new[]{"Lift travel time","100%","78%"},new[]{"Cranked lift time","100%","68%"},
            new[]{"Damage per shot you fire","40","52"},new[]{"Gate repair during a ward","None","5 a second"},
            new[]{"Refund per broken gate","0","3"},new[]{"Aimed reload, lift moving","0.34s","0.25s"},
            new[]{"Ward per gem broken","0s","4s"},new[]{"Deepest floor","B2","B3"},
            new[]{"Lift after a delivery","Stays up","Goes back"}};
        public static readonly string[] Branches={"Defense","Mining","Combined"};
        public static int Branch(int i)=>i==Night.Homing?1:i/6;

        public static int Column(int i){
            for(int c=0;c<columns.Length;c++)if(Array.IndexOf(columns[c],i)>=0)return c;
            return 0;
        }
        public static float X(int i)=>Left+Column(i)*Step;
        public static float CenterY(int i){int c=Column(i);return Top+rows[c][Array.IndexOf(columns[c],i)]*Pitch;}
        public static float Y(int i)=>CenterY(i)-Height/2;
        public static List<int> Needs(int i){
            var list=new List<int>();
            foreach(int n in new[]{Night.TechNeeds[i],Night.TechCrossA[i],Night.TechCrossB[i]})if(n>=0)list.Add(n);
            return list;
        }
        public static List<int> Leads(int i){
            var list=new List<int>();
            foreach(var column in columns)foreach(int n in column)if(Needs(n).Contains(i))list.Add(n);
            return list;
        }
        // The upgrade and everything under it, as tech bits.
        public static int Path(int i){
            int bits=1<<i;
            foreach(int n in Needs(i))bits|=Path(n);
            return bits;
        }
        public static int PathCost(Night s,int i){
            int bits=Path(i)&~s.tech,cost=0;
            for(int n=0;n<Night.TechCosts.Length;n++)if((bits&(1<<n))!=0)cost+=Night.TechCosts[n];
            return cost;
        }
        // One step moves within a column. Larger steps move to the closest card in the next
        // column, preferring one joined by a line, and stop at the edge of the tree.
        public static int Move(int i,int step){
            int c=Column(i);
            if(Math.Abs(step)==1){
                int n=columns[c].Length;
                return columns[c][(Array.IndexOf(columns[c],i)+step+n)%n];
            }
            int to=c+Math.Sign(step),best=i;
            if(to<0||to>=columns.Length)return i;
            float score=float.MaxValue;
            foreach(int n in columns[to]){
                float d=Math.Abs(CenterY(n)-CenterY(i))-(Needs(n).Contains(i)||Needs(i).Contains(n)?1:0);
                if(d<score){score=d;best=n;}
            }
            return best;
        }
        static bool In(float x,float y,float l,float t,float w,float h)=>x>=l&&x<=l+w&&y>=t&&y<=t+h;
        public static int HitTest(float x,float y){
            for(int i=0;i<Night.TechNames.Length;i++)if(In(x,y,X(i),Y(i),Width,Height))return i;
            return -1;
        }
        public static void Price(int i,out float x,out float y,out float w,out float h){
            x=X(i)+PriceX;y=Y(i)+PriceY;w=PriceW;h=PriceH;
        }
        public static bool BuyAt(int i,float x,float y){
            if(i<0)return false;
            Price(i,out float l,out float t,out float w,out float h);
            return In(x,y,l,t,w,h);
        }
        public static bool BuyButton(float x,float y)=>In(x,y,BuyX,BuyY,BuyW,BuyH);
    }

    public abstract partial class View
    {
        const int Lock=20,Check=21,Two=22,Stone=19,Board=0x1c1627,Card=0x33273f,Faded=0xb09bad,Thread=0x66547a;
        static readonly int[] branchColor={Gold,Blue,Ore};
        readonly float[] learnedAt=new float[32];
        int learned;
        static int Mix(int a,int b,float t){
            int Part(int shift)=>(int)(((a>>shift)&255)*(1-t)+((b>>shift)&255)*t);
            return Part(16)<<16|Part(8)<<8|Part(0);
        }
        float Measure(string text,int size){
            float w=0;
            foreach(char ch in text)w+=widths[Math.Max(0,Math.Min(94,ch-32))]*size/60f;
            return w;
        }
        // Returns the y below the last line.
        float Wrap(float x,float y,string text,int size,int color,float width){
            string line="";
            foreach(string word in text.Split(' ')){
                string longer=line==""?word:line+" "+word;
                if(line!=""&&Measure(longer,size)>width){Text(x,y,line,size,color);y+=size*1.2f;line=word;}
                else line=longer;
            }
            Text(x,y,line,size,color);
            return y+size*1.2f;
        }
        void Icon(int i,float x,float y,float size,int tint=0xffffff)=>Blit(1536+i%7*64,400+i/7*64,64,64,x,y,size,size,tint);
        void Border(float x,float y,float w,float h,float t,int c){
            Rect(x,y,w,t,c);Rect(x,y+h-t,w,t,c);Rect(x,y,t,h,c);Rect(x+w-t,y,t,h,c);
        }
        void Segment(float x0,float y0,float x1,float y1,float t,int c){
            Rect(Math.Min(x0,x1)-t/2,Math.Min(y0,y1)-t/2,Math.Abs(x1-x0)+t,Math.Abs(y1-y0)+t,c);
        }
        void Arrow(float x,float y,float r,int c){
            for(int i=0;i<r;i++)Rect(x-r+i,y-(r-i),1,(r-i)*2,c);
        }
        void Threads(Night s,int shown){
            const float gutter=290-ResearchBoard.Width;
            int path=ResearchBoard.Path(shown);
            // Quiet lines first so the selected route is never covered.
            for(int layer=0;layer<3;layer++)
            for(int child=0;child<Night.TechNames.Length;child++){
                var needs=ResearchBoard.Needs(child);
                if(needs.Count==0)continue;
                float cy=ResearchBoard.CenterY(child),end=ResearchBoard.X(child);
                bool pair=needs.Count==2,all=true;
                float join=child==16?ResearchBoard.X(4)+ResearchBoard.Width+gutter/2:end-gutter+(child==17?40:18);
                int Paint(bool owned,int parent,out int level,out float t){
                    bool on=(path&(1<<child))!=0,next=parent==shown;
                    level=on?2:owned||next?1:0;t=on?5:3;
                    return owned?Mint:on?Gold:next?Cream:Thread;
                }
                bool next=false;
                foreach(int parent in needs){
                    bool owned=s.HasTech(parent);all&=owned;next|=parent==shown;
                    int c=Paint(owned,parent,out int level,out float t);
                    if(level!=layer)continue;
                    float py=ResearchBoard.CenterY(parent),from=ResearchBoard.X(parent)+ResearchBoard.Width;
                    float bend=pair&&ResearchBoard.Column(parent)==1?join:from+gutter/2;
                    Segment(from,py,bend,py,t,c);
                    // The one long drop passes over two other lines. Break them so it does not read as a joint.
                    if(child==17&&parent==9)for(int k=0;k<2;k++)
                        Rect(bend-5,ResearchBoard.CenterY(k==0?12:15)-6,10,12,Board);
                    Segment(bend,py,bend,cy,t,c);
                    Segment(bend,cy,pair?join:end-7,cy,t,c);
                    if(!pair)Arrow(end,cy,t+5,c);
                }
                if(!pair)continue;
                int stem=Paint(all,next?shown:-1,out int top,out float thick);
                if(top!=layer)continue;
                Segment(join,cy,end-7,cy,thick,stem);Arrow(end,cy,thick+5,stem);
                Rect(join-8,cy-8,16,16,Board);Rect(join-7,cy-7,14,14,stem);
                Rect(join-4,cy-1,8,2,Ink);Rect(join-1,cy-4,2,8,Ink);
            }
        }
        void Node(Play app,int i,int shown){
            Night s=app.s;
            float x=ResearchBoard.X(i),y=ResearchBoard.Y(i),w=ResearchBoard.Width,h=ResearchBoard.Height;
            bool owned=s.HasTech(i),ready=s.CanResearch(i),open=true,pairOnly=s.PairOnly(i);
            foreach(int n in ResearchBoard.Needs(i))open&=s.HasTech(n);
            open&=!pairOnly;
            bool step=(ResearchBoard.Path(shown)&(1<<i))!=0;
            int tone=branchColor[ResearchBoard.Branch(i)];
            int fill=owned?0x234a49:ready?0x54394a:open?Card:0x261d31;
            float flash=owned?Sat(1-(clock-learnedAt[i])*1.4f):0;
            Rect(x,y,w,h,Mix(fill,Mint,flash*.35f));
            Rect(x,y,4,h,owned?Mint:open?tone:Mix(tone,Board,.55f));
            if(i==shown)Border(x-3,y-3,w+6,h+6,3,Cream);
            else if(step&&!owned)Border(x,y,w,h,2,Gold);
            else if(owned)Border(x,y,w,h,1+3*flash,Mix(0x4f9c8b,Mint,flash));
            else if(ready)Border(x,y,w,h,1,Mix(Gold,Cream,.5f+.5f*S(clock*3)));
            else Border(x,y,w,h,1,open?Mix(Pink,Board,.35f):0x4a3a56);
            Icon(i,x+9,y+8,40,open||owned?0xffffff:0x8d7f98);
            Text(x+56,y+5,Night.TechNames[i],18,owned?Mint:open?Cream:0xc4b1c4);
            Text(x+56,y+31,pairOnly?"Needs 2 witches":ResearchBoard.Brief[i],15,owned?0xa9d9cd:open?0xe3cfb4:Faded);
            ResearchBoard.Price(i,out float px,out float py,out float pw,out float ph);
            if(owned){Icon(Check,px+pw-26,py,24);return;}
            if(ready)Rect(px,py,pw,ph,Gold);
            Icon(pairOnly?Two:open?Stone:Lock,px+4,py+3,18);
            Text(px+38,py+2,Night.TechCosts[i].ToString(),18,ready?Ink:open?Pink:Faded,true);
        }
        void Details(Play app,int n){
            Night s=app.s;bool pad=app.pad.active;
            const float x=874,w=238;
            bool owned=s.HasTech(n),ready=s.CanResearch(n);
            int branch=ResearchBoard.Branch(n),cost=Night.TechCosts[n];
            var needs=ResearchBoard.Needs(n);
            Rect(862,92,262,572,0x2b2133);Rect(862,92,262,3,branchColor[branch]);
            Icon(n,x-4,102,52);
            Text(x+54,106,Night.TechNames[n],20,Cream);
            Text(x+54,131,ResearchBoard.Branches[branch],16,branchColor[branch]);
            Wrap(x,164,Night.TechInfo[n],16,Cream,w);
            var change=ResearchBoard.Change[n];
            Rect(x,232,w,62,Board);
            Text(x+10,238,change[0],15,Faded);
            Text(x+10,262,change[1],20,Cream);
            float ax=x+22+Measure(change[1],20);
            Rect(ax,273,14,3,Mint);Arrow(ax+22,274.5f,8,Mint);
            Text(ax+32,262,change[2],20,Mint);
            void Row(float y,int i,bool price){
                bool has=s.HasTech(i);
                Icon(has?Check:i,x,y,20);
                Text(x+27,y,Night.TechNames[i],16,has?Mint:Cream);
                if(!price)return;
                if(has)Text(x+w-Measure("Owned",15),y+1,"Owned",15,Mint);
                else{
                    string t=Night.TechCosts[i].ToString();float tw=Measure(t,16);
                    Text(x+w-tw,y,t,16,Ore);Icon(Stone,x+w-tw-19,y+2,16);
                }
            }
            Text(x,312,needs.Count==2?"Needs both":"Needs",15,Gold);
            if(needs.Count==0)Text(x,335,"Nothing. Available from the start.",15,Faded);
            for(int i=0;i<needs.Count;i++)Row(335+i*26,needs[i],true);
            Text(x,402,"Leads to",15,Gold);
            var leads=ResearchBoard.Leads(n);
            if(leads.Count==0)Text(x,425,"Nothing further",15,Faded);
            for(int i=0;i<leads.Count;i++)Row(425+i*25,leads[i],false);
            Rect(x,534,w,1,0x5d4c68);
            void Total(float y,string label,int amount,int color){
                Text(x,y,label,16,Faded);
                string t=amount.ToString();float tw=Measure(t,20);
                Text(x+w-tw,y-3,t,20,color);Icon(Stone,x+w-tw-24,y,20);
            }
            int route=ResearchBoard.PathCost(s,n);
            if(!owned){
                Total(545,"Cost",cost,s.stone>=cost?Ore:Pink);
                if(route>cost)Total(573,"With everything it needs",route,s.stone>=route?Ore:Pink);
            }
            float bx=ResearchBoard.BuyX,by=ResearchBoard.BuyY,bw=ResearchBoard.BuyW,bh=ResearchBoard.BuyH;
            if(app.deniedTime>0)bx+=5*S(app.deniedTime*50)*Sat(app.deniedTime*3);
            bool preview=app.hoverTech>=0&&app.hoverTech!=app.selectedTech;
            int missing=0,first=-1;
            foreach(int i in needs)if(!s.HasTech(i)){missing++;if(first<0)first=i;}
            string label=owned?"Owned":s.PairOnly(n)?"Needs a second witch":
                missing==2?"Buy both upgrades above first":missing==1?"Needs "+Night.TechNames[first]:
                !ready?"Need "+(cost-s.stone)+" more Witchstone":preview?"Click its price or press "+Bound(Act.Widen):(pad?"A":Bound(Act.Widen))+"     Buy for "+cost;
            if(ready&&!preview)Rect(bx,by,bw,bh,Gold);
            else{Rect(bx,by,bw,bh,owned?0x234a49:Board);Border(bx,by,bw,bh,1,owned?Mint:ready?Gold:app.deniedTime>0?Pink:0x66547a);}
            int size=ready&&!preview?21:16;
            Text(bx+bw/2,by+bh/2-size*.62f,label,size,ready&&!preview?Ink:owned?Mint:ready?Gold:Pink,true);
        }
        void Research(Play app){
            Night s=app.s;bool pad=app.pad.active;
            int shown=app.ShownTech;
            for(int i=0;i<Night.TechNames.Length;i++)
                if((s.tech&~learned&(1<<i))!=0)learnedAt[i]=clock;
            learned=s.tech;
            Panel(14,82,1124,630,Gold);
            Text(30,89,"Research",28,Gold);
            Icon(Stone,166,94,26);
            string stock=s.stone+" Witchstone";
            Text(197,93,stock,21,Ore);
            int waiting=0;foreach(int n in s.pile)waiting+=n;
            if(s.freight>0)Text(212+Measure(stock,21),96,"+"+s.freight+" on the lift",17,Blue);
            else if(waiting>0)Text(212+Measure(stock,21),96,"+"+waiting+" in the mine",17,Blue);
            float lx=496;
            void Legend(int fill,int edge,string name){
                Rect(lx,99,15,15,fill);Border(lx,99,15,15,2,edge);
                Text(lx+21,97,name,15,Cream);lx+=36+Measure(name,15);
            }
            Legend(0x234a49,Mint,"Owned");Legend(Gold,Gold,"Buy now");
            Legend(Card,Pink,"Save up");Legend(0x261d31,0x66547a,"Locked");
            string[] heads={"Start here","Needs one upgrade","Needs two upgrades"};
            for(int c=0;c<3;c++)Text(30+c*290+ResearchBoard.Width/2,126,heads[c],16,Faded,true);
            Threads(s,shown);
            for(int i=0;i<Night.TechNames.Length;i++)Node(app,i,shown);
            Details(app,shown);
            Rect(30,673,1094,1,0x4a3a56);
            float hx=30;
            void Hint(string key,string action){
                Text(hx,683,key,16,Gold);hx+=Measure(key,16)+7;
                Text(hx,683,action,16,Cream);hx+=Measure(action,16)+24;
            }
            if(pad){Hint("D-pad / Stick","Move");Hint("LB / RB","Column");Hint("A","Buy");Hint("B","Close");}
            else{
                Hint("Point","Preview");Hint("Click","Select");Hint("Click price","Buy");
                Hint("Arrows","Move");Hint(Bound(Act.Widen)+" / Enter","Buy");Hint(Bound(Act.Research),"Close");
            }
            string note=app.lesson!=null?"The forest is waiting":"The night keeps going";
            Text(1124-Measure(note,16),683,note,16,app.lesson!=null?Mint:Pink);
        }
    }
}
