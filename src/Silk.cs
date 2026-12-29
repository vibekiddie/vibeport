using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
namespace Vibeport {
    internal static partial class Art {
        internal static float Unit(float x){return Math.Max(0,Math.Min(1,x));}
        internal static void Diamond(Graphics g,int shade,float x,float y,float w,float h){
            using(var b=new SolidBrush(Gray(shade)))g.FillPolygon(b,new[]{new PointF(x,y-h),new PointF(x+w,y),new PointF(x,y+h),new PointF(x-w,y)});
        }
        internal static void Trace(Graphics g,int shade,float width,params float[] coords){
            var p=new PointF[coords.Length/2];
            for(int i=0;i<p.Length;i++)p[i]=new PointF(coords[i*2],coords[i*2+1]);
            using(var pen=new Pen(Gray(shade),width))g.DrawLines(pen,p);
        }
        internal static GraphicsPath Round(float x,float y,float w,float h,float r){
            var p=new GraphicsPath();float d=r*2;
            p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);
            p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();return p;
        }
        internal static void Box(Graphics g,float x,float y,float w,float h,float r,int fill,int border=-1){
            using(var p=Round(x,y,w,h,r)){
                using(var b=new SolidBrush(Gray(fill)))g.FillPath(b,p);
                if(border>=0)using(var pen=new Pen(Gray(border)))g.DrawPath(pen,p);
            }
        }
        internal static Bitmap Waves(float z){
            var b=new Bitmap((int)(900*z),(int)(324*z),PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(b)){
                g.Clear(Gray(12));g.ScaleTransform(z,z);g.SmoothingMode=SmoothingMode.AntiAlias;
                using(var path=new GraphicsPath()){
                    path.AddEllipse(18,0,864,324);
                    using(var light=new PathGradientBrush(path)){
                        light.CenterColor=Gray(58);light.SurroundColors=new[]{Gray(12)};g.FillPath(light,path);
                    }
                }
                for(int side=0;side<2;side++){
                    var state=g.Save();
                    if(side==1){g.TranslateTransform(900,0);g.ScaleTransform(-1,1);}
                    for(int i=0;i<64;i++){
                        float f=i/63f;
                        float shift=side==0?0:28;
                        int alpha=(int)(16+124*Math.Pow(1-f,3));
                        using(var pen=new Pen(Color.FromArgb(alpha,255,255,255),.87f)){
                            g.DrawBezier(pen,-5,99+174*f+shift,124,319-324*f+shift,208,15+284*f,422,161+21*f);
                        }
                    }
                    g.Restore(state);
                }
                using(var fade=new LinearGradientBrush(new Rectangle(0,0,900,324),Gray(12),Gray(12),0f)){
                    var c=Color.FromArgb(0,12,12,12);
                    fade.InterpolationColors=new ColorBlend{Positions=new[]{0f,.19f,.315f,.685f,.81f,1f},Colors=new[]{Color.FromArgb(67,12,12,12),c,Gray(12),Gray(12),c,Color.FromArgb(67,12,12,12)}};
                    g.FillRectangle(fade,0,0,900,324);
                }
                using(var fade=new LinearGradientBrush(new Rectangle(0,0,900,324),Gray(12),Gray(12),90f)){
                    var c=Color.FromArgb(0,12,12,12);
                    fade.InterpolationColors=new ColorBlend{Positions=new[]{0f,.23f,.79f,1f},Colors=new[]{Gray(12),c,c,Gray(12)}};
                    g.FillRectangle(fade,0,0,900,324);
                }
            }
            // Each static wave pixel is grayscale. Store a single channel.
            using(b){
                int half=(int)Math.Round(z*285);
                var result=new Bitmap(2*half,b.Height,PixelFormat.Format8bppIndexed);
                var colors=result.Palette;
                for(int i=0;i<256;i++)colors.Entries[i]=Gray(i);
                result.Palette=colors;
                var area=new Rectangle(0,0,b.Width,b.Height);
                var src=b.LockBits(area,ImageLockMode.ReadOnly,b.PixelFormat);
                var dst=result.LockBits(new Rectangle(0,0,result.Width,result.Height),ImageLockMode.WriteOnly,result.PixelFormat);
                try{
                    var rgba=new byte[src.Stride];
                    var row=new byte[dst.Stride];
                    int width=b.Width,height=b.Height;
                    for(int y=0;y<height;y++){
                        System.Runtime.InteropServices.Marshal.Copy(IntPtr.Add(src.Scan0,y*src.Stride),rgba,0,rgba.Length);
                        for(int x=0;x<half;x++){row[x]=rgba[x*4];row[half+x]=rgba[(width-half+x)*4];}
                        System.Runtime.InteropServices.Marshal.Copy(row,0,IntPtr.Add(dst.Scan0,y*dst.Stride),row.Length);
                    }
                }finally{b.UnlockBits(src);result.UnlockBits(dst);}
                return result;
            }
        }
        // Orthographic trefoil. Depth and surface reflection are computed only once.
        internal static Bitmap Sculpture(float zoom){
            int n=(int)Math.Ceiling(210*Math.Max(1,zoom)*1.65);
            double k=n/210.0;
            var depth=new float[n*n];var pixels=new int[n*n];
            // Compute reflections only for the nearest visible surface.
            for(int i=0;i<1024;i++){
                double t=2*Math.PI*i/1024;
                double x=k*(105+26*(Math.Sin(t)+2*Math.Sin(2*t)));
                double y=k*(105+26*(Math.Cos(t)-2*Math.Cos(2*t))+6);
                double z=k*(50-29*Math.Sin(3*t));
                double r=k*(15+2.5*Math.Cos(3*t));
                for(int row=Math.Max(0,(int)(y-r));row<=y+r && row<n;row++){
                    double dy=(row-y)/r;
                    double span=Math.Sqrt(Math.Max(0,1-dy*dy));
                    for(int col=Math.Max(0,(int)(x-span*r));col<=x+span*r && col<n;col++){
                        double dx=(col-x)/r,a=1-dy*dy-dx*dx;
                        if(a<=0)continue;
                        double dz=Math.Sqrt(a),d=z+r*dz;
                        int j=row*n+col;
                        if(d<=depth[j])continue;
                        depth[j]=(float)d;
                        pixels[j]=i;
                    }
                }
            }
            for(int j=0;j<pixels.Length;j++){
                if(depth[j]==0)continue;
                double t=2*Math.PI*pixels[j]/1024;
                double radius=15+2.5*Math.Cos(3*t);
                double dx=(j%n/k-105-26*(Math.Sin(t)+2*Math.Sin(2*t)))/radius;
                double dy=(j/n/k-111-26*(Math.Cos(t)-2*Math.Cos(2*t)))/radius;
                double dz=Math.Sqrt(Math.Max(0,1-dy*dy-dx*dx));
                double v=2*dz*(-.86*dy-.38*dx+.32*dz)-.32;
                double q=2*dz*(.94*dx-.33*dy);
                double light=23+125*Math.Max(0,v)+132*Math.Exp(-44*(v-.68)*(v-.68))
                    +172*Math.Exp(-80*(v+.53)*(v+.53))+85*Math.Pow(1-dz,3)+88*Math.Pow(Math.Abs(q),12);
                light*=.82-.18*Math.Sin(3*t);
                pixels[j]=unchecked((int)0xff000000)|Math.Min(255,(int)light)*65793;
            }
            using(var img=new Bitmap(n,n,PixelFormat.Format32bppPArgb)){
                var data=img.LockBits(new Rectangle(0,0,n,n),ImageLockMode.WriteOnly,img.PixelFormat);
                System.Runtime.InteropServices.Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
                img.UnlockBits(data);
                int w=(int)Math.Round(210*zoom);
                var result=new Bitmap(w,w,img.PixelFormat);
                using(var g=Graphics.FromImage(result)){
                    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                    g.DrawImage(img,0,0,w,w);
                }
                return result;
            }
        }
    }
}
