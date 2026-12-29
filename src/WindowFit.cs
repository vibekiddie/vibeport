using System;
using System.Drawing;
internal static class WindowFit {
 internal static Rectangle Center(Rectangle area,int width,int height,float dpi,out float z){
  int gap=Math.Min(20,Math.Min(area.Width,area.Height)/20);
  z=Math.Min(Math.Max(1,dpi/96f),Math.Min((area.Width-gap)/(float)width,(area.Height-gap)/(float)height));
  int w=Math.Max(1,(int)Math.Round(z*width)),h=Math.Max(1,(int)Math.Round(z*height));
  return new Rectangle(area.X+(area.Width-w)/2,area.Y+(area.Height-h)/2,w,h);
 }
 internal static Point Clamp(Rectangle work,Size size,Point p){
  return new Point(Math.Max(work.Left,Math.Min(work.Right-size.Width,p.X)),Math.Max(work.Top,Math.Min(work.Bottom-size.Height,p.Y)));
 }
}