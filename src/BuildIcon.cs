using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Drawing.Drawing2D;
class BuildIcon {
    // Personal chat pack. These captions never replace real task output.
    static Bitmap WithLabel(Bitmap sprite,string text) {
        using(var b=new Bitmap(864,864,PixelFormat.Format32bppPArgb))
        using(var g=Graphics.FromImage(b))
        using(var path=new GraphicsPath())
        using(var font=new FontFamily("Microsoft YaHei UI"))
        using(var fmt=StringFormat.GenericTypographic) {
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.DrawImage(sprite,66,8,732,732);
            path.AddString(text,font,(int)FontStyle.Bold,114,PointF.Empty,fmt);
            var box=path.GetBounds();
            float scale=Math.Min(1,772/box.Width);
            g.TranslateTransform(432,758);
            g.RotateTransform(-3);
            g.ScaleTransform(scale,scale);
            g.TranslateTransform(-box.X-box.Width/2,-box.Y-box.Height/2);
            using(var rim=new Pen(Color.FromArgb(255,255,252),30))
            using(var stroke=new Pen(Color.FromArgb(25,53,70),6))
            using(var fill=new LinearGradientBrush(box,Color.FromArgb(32,112,110),Color.FromArgb(25,53,70),LinearGradientMode.Vertical)){
                rim.LineJoin=stroke.LineJoin=LineJoin.Round;
                g.DrawPath(rim,path);g.DrawPath(stroke,path);g.FillPath(fill,path);
            }
            var tile=new Bitmap(432,432,PixelFormat.Format32bppArgb);
            using(var p=Graphics.FromImage(tile)){
                p.InterpolationMode=InterpolationMode.HighQualityBicubic;
                p.PixelOffsetMode=PixelOffsetMode.HighQuality;
                p.DrawImage(b,0,0,432,432);
            }
            return tile;
        }
    }
    // Each full-size tile is also usable as an independent transparent chat sticker.
    static void BuildReactions() {
        string[] names={"抱心","递咖啡","嗦面","认真读书","星星眼","泪汪汪","犯困","打气","放大镜"};
        string[] lines={"抱一下再写","靠咖啡续命","先嗦两口","假装听懂了","它收敛了！","我就改了一行","我眯五分钟","再跑最后一遍","让我康康"};
        int[] columns={0,412,833,1254},rows={0,416,833,1254};
        const int cell=432,small=128;
        Directory.CreateDirectory("checks/stickers");
        Directory.CreateDirectory("checks/stickers/科研配字");
        using(var contact=new Bitmap(672,672))
        using(var preview=Graphics.FromImage(contact))
        using(var src=new Bitmap("src/reactions.png"))
        using(var atlas=new Bitmap(3*small,3*small,PixelFormat.Format32bppArgb))
        using(var target=Graphics.FromImage(atlas)){
            if(src.Width!=columns[3] || src.Height!=rows[3])throw new InvalidDataException("Unexpected reaction atlas size");
            target.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            target.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
            preview.Clear(Color.FromArgb(229,241,239));
            preview.InterpolationMode=InterpolationMode.HighQualityBicubic;
            preview.PixelOffsetMode=PixelOffsetMode.HighQuality;
            for(int i=0;i<9;i++){
                int x=i%3,y=i/3;
                var box=Rectangle.FromLTRB(columns[x],rows[y],columns[x+1],rows[y+1]);
                using(var crop=src.Clone(box,PixelFormat.Format32bppArgb))
                using(var tile=new Bitmap(cell,cell,PixelFormat.Format32bppArgb)){
                    using(var g=Graphics.FromImage(tile))
                        g.DrawImageUnscaled(crop,(cell-box.Width)/2,(cell-box.Height)/2);
                    tile.Save(Path.Combine("checks/stickers","0"+(i+1)+"-"+names[i]+".png"),ImageFormat.Png);
                    target.DrawImage(tile,x*small,y*small,small,small);
                    using(var sticker=WithLabel(tile,lines[i])){
                        sticker.Save(Path.Combine("checks/stickers/科研配字","0"+(i+1)+"-"+lines[i]+".png"),ImageFormat.Png);
                        preview.DrawImage(sticker,x*224+6,y*224+6,212,212);
                    }
                }
            }
            atlas.Save("checks/reactions.png",ImageFormat.Png);
            contact.Save("checks/Stickers.png",ImageFormat.Png);
        }
    }
    public static void Main() {
        BuildReactions();
        using(var a=new Bitmap("src/atlas.png"))
        using(var f=new BinaryWriter(File.Create("checks/paw.ico"))) {
            int[] dims={16,24,32,48,64,128,256};
            f.Write((ushort)0);f.Write((ushort)1);f.Write((ushort)dims.Length);
            int pos=6+dims.Length*16;
            var chunks=new MemoryStream();
            foreach(int n in dims)using(var b=new Bitmap(n,n,PixelFormat.Format32bppArgb))
            using(var g=Graphics.FromImage(b))using(var data=new MemoryStream()) {
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.SetClip(new RectangleF(0,0,n,n*.885f));
                g.DrawImage(a,new Rectangle(0,0,n,n),new Rectangle(702,1,130,130),GraphicsUnit.Pixel);
                b.Save(data,ImageFormat.Png);
                f.Write((byte)n);f.Write((byte)n);f.Write((ushort)0);f.Write((ushort)1);f.Write((ushort)32);
                f.Write((int)data.Length);f.Write(pos);
                pos+=(int)data.Length;chunks.Write(data.ToArray(),0,(int)data.Length);
            }
            f.Write(chunks.ToArray());
        }
    }
}
