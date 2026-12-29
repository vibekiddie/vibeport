using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Vibeport {
    // Capture the real renderer with a deterministic timeline and simulated check results.
    internal static class Film {
        internal static void Save(MainWindow app,string path){
            const int count=116;
            byte[] last=null;
            using(var gif=new BinaryWriter(File.Create(path))){
                for(int i=0;i<count;i++){
                    using(var frame=app.MotionSample(i/20.0,1))
                    using(var indexed=new Bitmap(frame.Width,frame.Height,PixelFormat.Format8bppIndexed))
                    using(var buffer=new MemoryStream()){
                        int w=frame.Width,h=frame.Height;
                        var palette=indexed.Palette;
                        for(int n=0;n<256;n++)palette.Entries[n]=Color.FromArgb(n,n,n);
                        indexed.Palette=palette;
                        var area=new Rectangle(0,0,w,h);
                        var src=frame.LockBits(area,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                        var dst=indexed.LockBits(area,ImageLockMode.WriteOnly,PixelFormat.Format8bppIndexed);
                        try{
                            var line=new int[w];
                            var row=new byte[w];
                            if(last==null)last=new byte[w*h];
                            for(int y=0;y<h;y++){
                                Marshal.Copy(IntPtr.Add(src.Scan0,y*src.Stride),line,0,w);
                                for(int x=0;x<w;x++){
                                    int gray=line[x]&255,p=y*w+x;
                                    if(i>0 && Math.Abs(gray-last[p])<=2)row[x]=255;
                                    else row[x]=last[p]=(byte)Math.Min(254,gray);
                                }
                                Marshal.Copy(row,0,IntPtr.Add(dst.Scan0,y*dst.Stride),w);
                            }
                        }finally{frame.UnlockBits(src);indexed.UnlockBits(dst);}
                        indexed.Save(buffer,ImageFormat.Gif);
                        byte[] bytes=buffer.ToArray();
                        int offset=13+768;
                        if((bytes[10]&135)!=135 || bytes[bytes.Length-1]!=59)throw new InvalidDataException("GIF palette");
                        if(i==0){
                            gif.Write(Encoding.ASCII.GetBytes("GIF89a"));
                            gif.Write(bytes,6,offset-6);
                            gif.Write(new byte[]{33,255,11});
                            gif.Write(Encoding.ASCII.GetBytes("NETSCAPE2.0"));
                            gif.Write(new byte[]{3,1,0,0,0});
                        }
                        while(bytes[offset]==33){
                            offset+=2;
                            while(bytes[offset]!=0)offset+=bytes[offset]+1;
                            offset++;
                        }
                        if(bytes[offset]!=44)throw new InvalidDataException("GIF frame");
                        gif.Write(new byte[]{33,249,4,(byte)(i==0?4:5),5,0,255,0});
                        gif.Write(bytes,offset,bytes.Length-offset-1);
                    }
                }
                gif.Write((byte)59);
            }
            using(var check=Image.FromFile(path)){
                if(check.GetFrameCount(FrameDimension.Time)!=count)throw new InvalidDataException("GIF timeline");
            }
        }
    }
}
