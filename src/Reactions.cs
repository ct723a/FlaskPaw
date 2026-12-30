using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;

namespace FlaskPaw {
    // The numerical order matches the three rows of the embedded sheet.
    enum Reaction { None=-1, Heart, Coffee, Noodles, Study, Stars, Tears, Nap, Cheer, Inspect }

    sealed class Reactions : IDisposable {
        static readonly string[] faces={
            "(づ•ω•)づ","(^▽^)っ","(｡•～•｡)","( ..)φ","ヽ(≧▽≦)ﾉ",
            "(╥﹏╥)","(-ω-)zZ","o(≧ω≦)o","(•ω•)?"
        };
        static readonly string[] mini={"(^ω^)","(^o^)","(•~•)","(..)φ","(≧▽≦)","(T_T)","(-_-)z","(^o^)/","(o_o)?"};
        public static string Face(Reaction kind,int size) {
            return kind==Reaction.None?null:(size<240?mini:faces)[(int)kind];
        }
        public static Reaction Interactive(Activity mode) {
            switch(mode) {
                case Activity.Pat:return Reaction.Heart;
                case Activity.Coffee:return Reaction.Coffee;
                case Activity.Lunch:return Reaction.Noodles;
                case Activity.Notes:return Reaction.Study;
                case Activity.Ended:return Reaction.Stars;
                case Activity.Error:return Reaction.Tears;
                case Activity.Tired:return Reaction.Nap;
                case Activity.Stretch:return Reaction.Cheer;
                case Activity.Running:return Reaction.Inspect;
                default:return Reaction.None;
            }
        }
        public static Reaction TaskEvent(Reading reading) {
            switch(reading.Kind) {
                case Activity.Ended:return Reaction.Stars;
                case Activity.Error:return Reaction.Tears;
                case Activity.Notes:
                    if(reading.Detail=="图已导出" || (reading.Detail!=null && reading.Detail.StartsWith("新图 · ",StringComparison.Ordinal)))
                        return Reaction.Inspect;
                    break;
            }
            return Reaction.None;
        }
        readonly Bitmap[] stickers=new Bitmap[9];
        public Reactions() {
            using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("reactions"))
            using(var sheet=new Bitmap(stream)) {
                int n=sheet.Width/3;
                for(int i=0;i<9;i++)stickers[i]=sheet.Clone(new Rectangle(i%3*n,i/3*n,n,n),PixelFormat.Format32bppPArgb);
            }
        }
        public void Dispose(){foreach(var b in stickers)b.Dispose();}
        // A single entrance and exit. Progress polling never drives the animation.
        public void Draw(Graphics g,Reaction kind,double age) {
            if(kind==Reaction.None || age<=.10 || age>=3.1)return;
            double enter=Math.Min(1,(age-.10)/.30),exit=Math.Min(1,(3.1-age)/.40);
            double fade=Math.Min(1,enter*2)*exit;
            double size=(.5+.5*(1-Math.Pow(1-enter,3))+.105*Math.Sin(enter*Math.PI))*(.85+.15*exit);
            var state=g.Save();
            g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            float x=kind==Reaction.Heart || kind==Reaction.Tears?486:437;
            g.TranslateTransform(x,(float)(118+22*(1-enter)-15*(1-exit)-4*Math.Sin(3.8*age)));
            g.RotateTransform((float)(-9*(1-enter)+2.5*Math.Sin(age*3.3)));
            g.ScaleTransform((float)size,(float)size);
            var tile=stickers[(int)kind];
            const int width=126;
            if(fade>=.999)g.DrawImage(tile,-width/2,-width/2,width,width);
            else {
                var matrix=new ColorMatrix();matrix.Matrix33=(float)fade;
                using(var attr=new ImageAttributes()) {
                    attr.SetColorMatrix(matrix);
                    g.DrawImage(tile,new Rectangle(-width/2,-width/2,width,width),0,0,tile.Width,tile.Height,GraphicsUnit.Pixel,attr);
                }
            }
            g.Restore(state);
        }
    }
}
