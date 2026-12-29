using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;

namespace Vibeport {
    // All artwork uses local curves, including the application icon.
    internal static partial class Art {
        internal static Color Gray(int v){v=Math.Max(0,Math.Min(255,v));return Color.FromArgb(v,v,v);}
        internal static void Line(Graphics g,int v,float x,float y,float a,float b,float width=1) {
            using(var pen=new Pen(Gray(v),width))g.DrawLine(pen,x,y,a,b);
        }
        internal static void Circle(Graphics g,int v,float x,float y,float r,float width=1) {
            using(var p=new Pen(Gray(v),width))g.DrawEllipse(p,x-r,y-r,r*2,r*2);
        }
        internal static void Dot(Graphics g,int v,float x,float y,float r) {
            using(var brush=new SolidBrush(Gray(v)))g.FillEllipse(brush,x-r,y-r,r*2,r*2);
        }
        internal static void Star(Graphics g,int v,float x,float y,float r) {
            var pts=new PointF[8];
            for(int i=0;i<8;i++){
                double a=i*Math.PI/4;
                float radius=i%2==0?r:r*.24f;
                pts[i]=new PointF(x+(float)Math.Cos(a)*radius*.74f,y+(float)Math.Sin(a)*radius);
            }
            using(var b=new SolidBrush(Gray(v)))g.FillPolygon(b,pts);
        }
        internal static GraphicsPath Corners(float w,float h,float radius){
            var p=new GraphicsPath();
            float d=Math.Min(Math.Min(w,h),radius*2);
            p.AddArc(0,0,d,d,180,90);p.AddArc(w-d,0,d,d,270,90);
            p.AddArc(w-d,h-d,d,d,0,90);p.AddArc(0,h-d,d,d,90,90);p.CloseFigure();
            return p;
        }
        internal static Bitmap Badge(int side){
            var badge=new Bitmap(side,side);
            using(var shape=Sculpture(1))
            using(var g=Graphics.FromImage(badge)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(side/136f,side/136f);
                Dot(g,11,68,68,66);Circle(g,136,68,68,64,2);
                g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(shape,4,4,128,128);
            }
            return badge;
        }
        internal static void IconFile(string path){
            using(var output=new BinaryWriter(File.Create(path))){
                int[] sizes={16,24,32,48,64,128,256};
                output.Write((short)0);output.Write((short)1);output.Write((short)sizes.Length);
                int offset=6+16*sizes.Length;
                var all=new MemoryStream();
                using(var shape=Sculpture(1.5f))foreach(int size in sizes){
                    using(var b=new Bitmap(size,size))
                    using(var g=Graphics.FromImage(b)){
                        g.SmoothingMode=SmoothingMode.AntiAlias;
                        g.TranslateTransform(size/2f,size/2f);
                        float s=size/136f;
                        g.ScaleTransform(s,s);
                        Dot(g,11,0,0,66);
                        Circle(g,136,0,0,64,2);
                        g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(shape,-64,-64,128,128);
                        using(var data=new MemoryStream()){
                            b.Save(data,ImageFormat.Png);
                            output.Write((byte)size);output.Write((byte)size);output.Write((short)0);
                            output.Write((short)1);output.Write((short)32);
                            output.Write((int)data.Length);output.Write(offset);
                            offset+=(int)data.Length;data.WriteTo(all);
                        }
                    }
                }
                output.Write(all.ToArray());all.Dispose();
            }
        }
    }
}
