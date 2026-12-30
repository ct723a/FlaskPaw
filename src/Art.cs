using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Collections.Generic;

namespace FlaskPaw {
    // Poses use a common ground line. The waist and tail are independent pivots.
    sealed class Art : IDisposable {
        public const int Side=620;
        const int Anchor=283, Ground=546;
        static readonly int[] X={756,266,1268,265,758};
        static readonly int[] Y={501,501,501,1013,1013};
        readonly Bitmap[] legs=new Bitmap[11], upper=new Bitmap[11], shut=new Bitmap[11];
        readonly Bitmap tail;
        readonly Bitmap[] leap=new Bitmap[12];
        static readonly int[] footX={212,548,903,1256,197,543,900,1254,195,545,905,1261};
        static readonly int[] footY={345,343,342,342,707,691,655,690,1073,1072,1071,1073};
        static readonly double[] beats={.055,.134,.235,.297,.344,.421,.554,.640,.710,.780,.854,.930};
        static readonly int[] hipDip={0,37,82,42,0,0,0,0,12,95,46,0};
        static readonly int[] legLift={0,0,0,0,0,23,63,42,0,0,0,0};
        static int Key(double elapsed){
            for(int i=0;i<beats.Length;i++)if(elapsed<beats[i])return i;
            return -1;
        }
        readonly Dictionary<Bitmap,Bitmap> cache=new Dictionary<Bitmap,Bitmap>();
        int cachedSide;
        void Fit(int side){
            if(cachedSide==side)return;
            foreach(var tex in cache.Values)tex.Dispose();
            cache.Clear();
            cachedSide=side;
            if(side==0)return;
            // Filter textures once on size changes. At runtime only interpolate sub-pixel transforms.
            double factor=Math.Min(1.0,1.18*side/Side);
            foreach(var set in new[]{legs,upper,shut,leap,new Bitmap[]{tail}})foreach(var part in set){
                if(part==null)continue;
                double scale=part==tail?factor*.76:(Array.IndexOf(leap,part)>=0?Math.Min(1,1.44*factor):factor);
                var tex=new Bitmap((int)Math.Ceiling(part.Width*scale),(int)Math.Ceiling(part.Height*scale),PixelFormat.Format32bppPArgb);
                using(var g=Graphics.FromImage(tex)) {
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode=PixelOffsetMode.HighQuality;
                    g.DrawImage(part,0,0,tex.Width,tex.Height);
                }
                cache[part]=tex;
            }
        }
        readonly FontFamily face;
        readonly FontFamily symbols=new FontFamily("Microsoft YaHei UI");
        readonly Reactions stickers=new Reactions();
        public bool ShowStickers=true,ShowFaces=true;
        string lastFace;
        Bitmap lettering;
        string lastCaption;
        int captionSide;
        static readonly Color Ink=Color.FromArgb(20,40,60);
        static readonly Color Aqua=Color.FromArgb(79,239,201);
        static readonly Color Amber=Color.FromArgb(255,169,78);
        static readonly Color Gold=Color.FromArgb(255,218,104);
        static readonly Color Blue=Color.FromArgb(113,202,255);
        public static int Pose(Activity a) {return a==Activity.Missing?4:(int)a;}

        static Bitmap Part(Bitmap b, int x,int y,int w,int h) {
            return b.Clone(new Rectangle(x,y,w,h),PixelFormat.Format32bppPArgb);
        }
        public Art() {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("art"))
            using(var b=new Bitmap(stream)) {
                tail=Part(b,1112,605,342,332);
                using(var js=Assembly.GetExecutingAssembly().GetManifestResourceStream("jump"))
                using(var sheet=new Bitmap(js)){
                    for(int j=0;j<12;j++){
                        int top=j<4?0:(j<8?354:723);
                        leap[j]=Part(sheet,footX[j]-135,top,270,footY[j]+3-top);
                    }
                }
                using(var ls=Assembly.GetExecutingAssembly().GetManifestResourceStream("life"))
                using(var sheet=new Bitmap(ls)){
                    int[] cx={277,756,1270,277,756,1270};
                    for(int j=0;j<6;j++){
                        int y=j<3?504:1016;
                        legs[j+5]=Part(sheet,cx[j]-170,y-289,340,292);
                        upper[j+5]=Part(sheet,cx[j]-170,y-500,340,218);
                    }
                }
                for(int i=0;i<5;i++) {
                    legs[i]=Part(b,X[i]-180,Y[i]-289,360,292);
                    upper[i]=Part(b,X[i]-180,Y[i]-500,360,218);
                    if(i==3||i==4)continue;
                    shut[i]=new Bitmap(360,218,PixelFormat.Format32bppPArgb);
                    using(var g=Graphics.FromImage(shut[i])) {
                        g.DrawImageUnscaled(upper[i],0,0);
                        g.TranslateTransform(180-X[i],500-Y[i]);
                        g.SmoothingMode=SmoothingMode.AntiAlias;
                        if(i==0) {
                            Lid(g,742,81,6,.34f);
                            Lid(g,771,86,9,-.4f);
                        } else if(i==1) {
                            Lid(g,259,79,12,.30f);
                            Lid(g,285,86,13,-.40f);
                        } else {
                            Lid(g,1262,97,3,.4f);
                            Lid(g,1291,103,10,-.32f);
                        }
                    }
                }
            }
            try { face=new FontFamily("YouYuan"); }
            catch(ArgumentException) { face=new FontFamily("Microsoft YaHei UI"); }
        }
        static void Lid(Graphics g, float x,float y,float tilt,float factor) {
            var mark=g.Save();
            g.TranslateTransform(x,y);g.RotateTransform(tilt);g.ScaleTransform(factor,.44f);
            using(var p=new GraphicsPath()) {
                p.AddBezier(-27,-9,-14,-24,12,-26,21,1);
                p.AddBezier(21,1,22,21,3,19,-8,18);
                p.AddBezier(-8,18,-18,16,-20,1,-27,-9);
                using(var b=new SolidBrush(Color.FromArgb(247,247,249)))g.FillPath(b,p);
            }
            using(var p=new Pen(Color.FromArgb(19,23,39),6)) {
                p.StartCap=p.EndCap=LineCap.Round;
                g.DrawBezier(p,-19,1,-13,10,4,11,15,4);
                p.Width=3;g.DrawLine(p,-19,1,-24,0);
            }
            g.Restore(mark);
        }
        public void Dispose(){
            foreach(var set in new[]{upper,legs,shut,leap})foreach(var b in set)if(b!=null)b.Dispose();
            Fit(0);tail.Dispose();face.Dispose();symbols.Dispose();stickers.Dispose();
            if(lettering!=null)lettering.Dispose();
        }

        static void Disc(Graphics g,Color c,double x,double y,double r) {
            using(var b=new SolidBrush(c))g.FillEllipse(b,(float)(x-r),(float)(y-r),(float)(r*2),(float)(r*2));
        }
        static void Spark(Graphics g,Color c,double x,double y,double r) {
            if(r<1)return;
            float a=(float)x,b=(float)y,h=(float)r,k=h*.26f;
            using(var brush=new SolidBrush(c)) g.FillPolygon(brush,new[]{
                new PointF(a,b-h),new PointF(a+k,b-k),new PointF(a+h*.80f,b),new PointF(a+k,b+k),
                new PointF(a,b+h),new PointF(a-k,b+k),new PointF(a-h*.8f,b),new PointF(a-k,b-k)});
        }
        // Render a single transparent line when the text or pet size changes.
        // Store premultiplied pixels so the same fine edges work on any wallpaper.
        Bitmap MakeLettering(string text,int side,string smile) {
            const int ss=3;
            float scale=side/(float)Side;
            float em=Math.Max(11.5f,33*scale);
            using(var path=new GraphicsPath())
            using(var fmt=StringFormat.GenericTypographic) {
                fmt.FormatFlags|=StringFormatFlags.NoWrap;
                // Leave a hair space between adjacent Han characters, keeping numbers intact.
                bool compact=side<240 && text.Length>11;
                if(!compact)text=System.Text.RegularExpressions.Regex.Replace(text,@"(?<=[\u3400-\u9fff])(?=[\u3400-\u9fff])","\u200a");
                if(compact)text=text.Replace("… · ","… ");
                text=text.Replace(" · ",compact?"\u2219":" \u2219 ");
                path.AddString(text,face,(int)FontStyle.Regular,em*ss,PointF.Empty,fmt);
                if(path.PointCount==0)return null;
                if(smile!=null) {
                    // Use a second face for the Japanese kana and math symbols.
                    var line=path.GetBounds();
                    using(var extra=new GraphicsPath()) {
                        extra.AddString(smile,symbols,(int)FontStyle.Regular,em*ss*.94f,PointF.Empty,fmt);
                        var b=extra.GetBounds();
                        using(var shift=new Matrix()){
                            shift.Translate(line.Right-b.Left+em*ss*.42f,line.Y-b.Y+(line.Height-b.Height)*.5f);
                            extra.Transform(shift);
                        }
                        if(line.Width+b.Width+em*ss*.42f<(side-8)*ss*1.08f)path.AddPath(extra,false);
                    }
                }
                var bounds=path.GetBounds();
                float fit=Math.Min(1f,Math.Min((side-10)*ss/Math.Max(1,bounds.Width),
                                              48*scale*ss/Math.Max(1,bounds.Height)));
                float height=bounds.Height*fit/ss;
                float ink=Math.Max(.32f,height*.047f);
                float edge=Math.Max(.90f,height*.078f);
                int pad=(int)Math.Ceiling(edge+ink+1.5f);
                int w=(int)Math.Ceiling(bounds.Width*fit/ss)+2*pad;
                int h=(int)Math.Ceiling(height)+2*pad;
                using(var place=new Matrix(fit,0,0,fit,(w*ss-bounds.Width*fit)/2-bounds.X*fit,
                                          (h*ss-bounds.Height*fit)/2-bounds.Y*fit))
                    path.Transform(place);
                using(var hi=new Bitmap(w*ss,h*ss,PixelFormat.Format32bppPArgb))
                using(var g=Graphics.FromImage(hi))
                using(var tint=new LinearGradientBrush(new Point(0,pad*ss),new Point(0,(h-pad)*ss),
                                                        Color.FromArgb(38,119,115),Color.FromArgb(36,65,84)))
                using(var rim=new Pen(Color.FromArgb(239,243,253,249),(ink+2*edge)*ss))
                using(var pen=new Pen(tint,ink*ss)) {
                    g.SmoothingMode=SmoothingMode.AntiAlias;
                    rim.LineJoin=pen.LineJoin=LineJoin.Round;
                    g.DrawPath(rim,path);
                    g.FillPath(tint,path);
                    g.DrawPath(pen,path);
                    var result=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
                    using(var target=Graphics.FromImage(result)) {
                        target.InterpolationMode=InterpolationMode.HighQualityBicubic;
                        target.PixelOffsetMode=PixelOffsetMode.HighQuality;
                        target.DrawImage(hi,0,0,w,h);
                    }
                    return result;
                }
            }
        }
        void DrawCaption(Graphics g,string text,int side,string smile) {
            if(String.IsNullOrWhiteSpace(text))return;
            if(lastCaption!=text || captionSide!=side || lastFace!=smile) {
                var next=MakeLettering(text,side,smile);
                if(lettering!=null)lettering.Dispose();
                lettering=next;lastCaption=text;captionSide=side;lastFace=smile;
            }
            if(lettering==null)return;
            var state=g.Save();
            g.ResetTransform();
            g.PixelOffsetMode=PixelOffsetMode.Default;
            int x=(int)Math.Round(Anchor*side/(double)Side-lettering.Width*.5);
            int y=(int)Math.Round(583*side/(double)Side-lettering.Height*.5);
            g.DrawImageUnscaled(lettering,Math.Max(0,x),y);
            g.Restore(state);
        }
        void Image(Graphics g,Bitmap b,int x,int y,float opacity) {
            if(opacity>=.999f){g.DrawImage(cache[b],x,y,b.Width,b.Height);return;}
            var m=new ColorMatrix();m.Matrix33=opacity;
            using(var ia=new ImageAttributes()){
                ia.SetColorMatrix(m);var tex=cache[b];g.DrawImage(tex,new Rectangle(x,y,b.Width,b.Height),0,0,tex.Width,tex.Height,GraphicsUnit.Pixel,ia);
            }
        }
        static double Cycle(double v){return v-Math.Floor(v);}
        void Body(Graphics g,int n,double time,float alpha) {
            if(alpha<.002f)return;
            var mark=g.Save();
            double breath=Math.Sin(time*2.36+.05);
            double lean=.64*Math.Sin(time*1.68);
            if(n==1)lean-=1.0+.85*Math.Sin(time*2.4);
            if(n==2)lean+=Math.Sin(time*4.28)*.82+.28*Math.Sin(time*14);
            if(n==3)lean+=Math.Sin(time*4)*.74;
            if(n==4)lean+=.6*Math.Sin(time*8.6);
            if(n==7)lean+=Math.Sin(time*2.6)*2.8;
            if(n==9)lean+=1.85*Math.Sin(time*5.8);
            if(n==10)lean+=2.3*Math.Sin(time*1.72);
            Image(g,legs[n],-legs[n].Width/2,-289,alpha);
            g.TranslateTransform(0,(float)(-286+1.6*breath));
            g.RotateTransform((float)lean);
            double phase=time%7.63;
            bool wink=(phase>2.15 && phase<2.31)||(phase>6.1 && phase<6.25)||(phase>6.42 && phase<6.54);
            Image(g,(wink && shut[n]!=null)?shut[n]:upper[n],-upper[n].Width/2,-214,alpha);
            g.Restore(mark);
        }
        void Science(Graphics g,int n,double t) {
            switch(n) {
            case 0:
                double s=Math.Sin(t*2.1);
                Spark(g,Color.FromArgb(245,255,253),-18,-363,Math.Max(0,10*s));
                Spark(g,Aqua,115,-365,Math.Max(0,-13*s));
                break;
            case 1:
                for(int i=0;i<4;i++){
                    double u=Cycle(t*.56+i*.25);
                    double x=-55-22*u+8*Math.Sin(u*6+i*1.9), y=-456-70*u;
                    int a=(int)(230*Math.Sin(Math.PI*u));
                    double r=(6+i%3*3)*(1.18-u*.4);
                    Disc(g,Color.FromArgb(a,Aqua),x,y,r);
                    Disc(g,Color.FromArgb(a,Color.White),x-r*.27,y-r*.25,r*.35);
                }
                Spark(g,Aqua,-73,-400,11+5*Math.Sin(t*3.5));
                break;
            case 2:
                for(int i=0;i<3;i++) {
                    double u=Cycle(t*.74+i/3.0);
                    using(var p=new Pen(Color.FromArgb((int)(245*Math.Sin(u*Math.PI)),Blue),6)) {
                        p.StartCap=p.EndCap=LineCap.Round;
                        float x=(float)(92+12*u), y=(float)(-287-u*68);
                        g.DrawLine(p,x,y,x+12+13*i,y-3);
                    }
                }
                break;
            case 3:
                for(int i=0;i<15;i++){
                    double u=t*.76-(i%5)*.065, side=i%2==0?1:-1;
                    if(u<=0||u>=1)continue;
                    double x=side*(86+(85+i%4*13)*Math.Sqrt(u)),y=-310-u*(320+(i%5)*58)+u*u*490;
                    var c=i%3==0?Gold:i%3==1?Aqua:Amber;
                    double r=Math.Sin(u*Math.PI)*(9+i%4*3);
                    if(i%3==0)Disc(g,c,x,y,r*.55);else Spark(g,c,x,y,r);
                }
                break;
            case 4:
                var mark=g.Save();g.TranslateTransform(113,(float)(-395+7*Math.Sin(t*5)));g.RotateTransform(12);
                using(var p=new Pen(Ink,24)){
                    p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,0,-24,0,7);p.Color=Amber;p.Width=15;g.DrawLine(p,0,-24,0,7);}
                Disc(g,Ink,0,31,12);Disc(g,Amber,0,31,8);g.Restore(mark);
                break;
            }
        }
        public int Reminder=-1;
        static void Hearts(Graphics g,double t){
            for(int j=0;j<3;j++){
                double u=Cycle(t*.55+j*.33);
                var m=g.Save();g.TranslateTransform((float)(74+u*55+j*11),(float)(-386-u*142));
                float q=(float)(Math.Sin(Math.PI*u)*(.65+j*.24));
                if(q>.015){
                    g.ScaleTransform(q,q);
                    using(var path=new GraphicsPath()){
                        path.AddBezier(0,12,-34,-9,-9,-26,0,-10);
                        path.AddBezier(0,-10,9,-26,34,-9,0,12);
                        using(var petal=new SolidBrush(Color.FromArgb(254,117,120)))g.FillPath(petal,path);
                        g.DrawPath(Pens.White,path);
                    }
                }
                g.Restore(m);
            }
        }
        void Clock(Graphics g,double t){
            var m=g.Save();
            g.TranslateTransform(Anchor+140,(float)(Ground-328+5*Math.Sin(t*2)));
            float z=1+(float)Math.Sin(t*3)*.045f*Reminder;
            g.ScaleTransform(z,z);
            Disc(g,Ink,0,0,34);Disc(g,Reminder>=3?Amber:Aqua,0,0,29);Disc(g,Color.White,0,0,23);
            using(var p=new Pen(Ink,4)){
                p.StartCap=p.EndCap=LineCap.Round;
                g.DrawLine(p,0,0,0,-16);
                g.RotateTransform(Reminder==4?0:Reminder==3?-56:Reminder==2?-30:96);
                g.DrawLine(p,0,0,0,-10);
            }
            g.Restore(m);
        }
        static int Daily(int mode,double age){
            if(mode==10)return 3;
            if(mode==6)return age%5<2.5?5:6;
            if(mode==7)return age%3.3<1.5?8:9;
            if(mode==8)return 7;
            if(mode==9)return 10;
            return mode;
        }
        static void Steam(Graphics g,int n,double t){
            if(n==7||n==10){
                if(n==7)Spark(g,Gold,105,-429,11+6*Math.Sin(4*t));
                else for(int i=0;i<3;i++){
                    double u=Cycle(t*.38+i*.333);
                    Disc(g,Color.FromArgb((int)(200*Math.Sin(u*Math.PI)),Blue),-104-36*u,-352-105*u,3+8*u);
                }
                return;
            }
            float x=n==5?22:n==6?-28:-35, y=n==6?-394:-335;
            for(int j=0;j<3;j++){
                double u=Cycle(t*.65+j/3.0);
                float yy=y-(float)u*58,xx=x-10*j+(float)Math.Sin(t*2+j)*4;
                using(var pen=new Pen(Color.FromArgb((int)(178*Math.Sin(Math.PI*u)),253,251,228),3.3f)){
                    pen.StartCap=pen.EndCap=LineCap.Round;
                    g.DrawBezier(pen,xx,yy,xx-12,yy-8,xx+9,yy-16,xx,yy-24);
                }
            }
        }
        public void Draw(Graphics g,int side,double t,Activity mode,double age,Activity prev,string caption,Color background,Reaction reaction=Reaction.None,double reactionAge=0) {
            Fit(side);g.ResetTransform();g.Clear(background);
            g.InterpolationMode=InterpolationMode.Bilinear;
            g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.ScaleTransform(side/(float)Side,side/(float)Side);
            var mark=g.Save();
            int n=Daily(Pose(mode),age),old=Daily(Pose(prev),0);
            int key=mode==Activity.Ended?Key(age):-1;
            // Anchor the contact poses by the paw pads. In flight keep the trunk on a
            // ballistic arc while the lifted knee brings the free foot up independently.
            double u=Math.Max(0,Math.Min(1,(age-.297)/.343));
            double height=key>=0?4*u*(1-u)*48:0;
            double raised=height+(key>=0?legLift[key]:0);
            double f=Math.Min(1,age/.115);f=f*f*(3-2*f);
            using(var brush=new SolidBrush(Color.FromArgb(46-(int)(height*.32),19,46,64)))
                g.FillEllipse(brush,Anchor-85+(float)height/2,Ground-12,170-(float)height,19);
            var tailMark=g.Save();
            float dip=key>=0?hipDip[key]:0;
            g.TranslateTransform(Anchor+42,(float)(Ground-245-height+dip*.82));
            double wag=-31+8*Math.Sin(t*2.65)+2*Math.Sin(t*5.3+.6);
            if(n==3 && age<1.6)wag+=12*Math.Sin((age-.14)*9.5)*Math.Min(1,age*7)*Math.Exp(-age*.65);
            g.RotateTransform((float)wag);g.ScaleTransform(-.76f,.76f);
            g.DrawImage(cache[tail],-211,-56,342,332);
            g.Restore(tailMark);
            if(key>=0){
                var frame=leap[key];
                g.TranslateTransform(Anchor,(float)(Ground-raised));
                g.ScaleTransform(1.412f,1.412f);
                g.DrawImage(cache[frame],-135,3-frame.Height,270,frame.Height);
            }else{
                g.TranslateTransform(Anchor,Ground);
                if(age>.115)old=n;
                if(old!=n && f<1)Body(g,old,t,(float)(1-f));
                Body(g,n,t,(float)(old==n?1:f));
            }
            g.Restore(mark);
            mark=g.Save();g.TranslateTransform(Anchor,Ground);
            if(mode==Activity.Pat)Hearts(g,t);
            else if(n==3){
                if(age>.30 && age<2.1)Science(g,n,age-.30);
            }else if(n>=5) Steam(g,n,t);
            else if(f>.36||old==n)Science(g,n,t);
            g.Restore(mark);
            if(Reminder>=0) Clock(g,t);
            if(Reminder>=0)reaction=Reaction.None;
            if(ShowStickers)stickers.Draw(g,reaction,reactionAge);
            DrawCaption(g,caption,side,ShowFaces?Reactions.Face(reaction,side):null);
        }
    }
}
