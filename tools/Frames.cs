using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace FlaskPaw {
    static class Frames {
        static void Main() {
            const int side=320;
            string dir=Directory.CreateDirectory("checks/portable/frames").FullName;
            using(var art=new Art())
            using(var frame=new Bitmap(side,side,PixelFormat.Format32bppPArgb))
            using(var g=Graphics.FromImage(frame)) {
                // Keep the same pose indices on desktop, Android and the mobile web.
                for(int row=0;row<10;row++) {
                    var pose=(Activity)(row>=5?row+1:row);
                    for(int i=0;i<24;i++){
                        double t=i*.099;
                        double age=pose==Activity.Ended?i*.079+.013:
                            pose==Activity.Coffee?i*5.0/24:
                            pose==Activity.Lunch?i*3.3/24:t;
                        art.Draw(g,side,t,pose,age,pose,null,Color.Transparent);
                        frame.Save(Path.Combine(dir,(row*24+i)+".png"),ImageFormat.Png);
                    }
                }
            }
        }
    }
}
