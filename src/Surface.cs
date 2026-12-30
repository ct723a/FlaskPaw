using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace FlaskPaw {
    // Allocate once per size. Pixels are premultiplied BGRA in a top-down DIB.
    sealed class Surface : IDisposable {
        [StructLayout(LayoutKind.Sequential)]
        struct Header {
            public int size,width,height;
            public short planes,bits;
            public int compression,imageBytes,xRes,yRes,used,important;
        }
        [StructLayout(LayoutKind.Sequential,Pack=1)]
        struct Blend {public byte op,flags,opacity,alphaFormat;}
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll",SetLastError=true)] static extern IntPtr CreateDIBSection(IntPtr dc,ref Header h,uint use,out IntPtr pixels,IntPtr section,uint off);
        [DllImport("gdi32.dll")]static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
        [DllImport("user32.dll",SetLastError=true)]static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr dest,ref Point pos,ref Size size,IntPtr dc,ref Point src,uint color,ref Blend blend,uint flags);
        IntPtr dc,dib,old;
        public readonly Bitmap Pixels;
        public readonly Graphics G;
        public readonly int Side;
        public Surface(int n){
            Side=n;
            dc=CreateCompatibleDC(IntPtr.Zero);
            var header=new Header{size=40,width=n,height=-n,planes=1,bits=32};
            IntPtr data;
            dib=CreateDIBSection(dc,ref header,0,out data,IntPtr.Zero,0);
            if(dib==IntPtr.Zero){DeleteDC(dc);throw new Win32Exception();}
            old=SelectObject(dc,dib);
            Pixels=new Bitmap(n,n,n*4,PixelFormat.Format32bppPArgb,data);
            G=Graphics.FromImage(Pixels);
        }
        public bool Show(IntPtr hwnd,Point pos) {
            G.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
            Size s=new Size(Side,Side);var src=Point.Empty;
            var alpha=new Blend{opacity=255,alphaFormat=1};
            return UpdateLayeredWindow(hwnd,IntPtr.Zero,ref pos,ref s,dc,ref src,0,ref alpha,2);
        }
        public void Dispose() {
            G.Dispose();Pixels.Dispose();SelectObject(dc,old);DeleteObject(dib);DeleteDC(dc);
        }
    }
}
