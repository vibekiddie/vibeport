using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace Vibeport {
    internal static partial class Art {
        // Custom lowercase lettering on a 32-unit grid.
        static void Glyph(Graphics g, float left, params float[] xy){
            var points=new PointF[xy.Length/2];
            for(int i=0;i<points.Length;i++)points[i]=new PointF(xy[2*i]+left,xy[2*i+1]);
            g.FillPolygon(Brushes.White,points);
        }
        internal static void Wordmark(Graphics g,float x,float y,float scale){
            var s=g.Save();
            g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);g.ShearWord();
            Glyph(g,5, 0,9,4,6,7,9,7,20,10,22,13,19,13,10,11,9,15,6,18,9,18,18,9,26,2,22,2,11);
            Glyph(g,24, 0,9,4,6,7,9,7,21,10,23,6,26,2,23,2,11);
            Glyph(g,24, 1,3,5,0,8,3,4,6);
            Glyph(g,36, 0,3,7,0,7,10,12,6,18,9,18,20,10,26,2,23,2,5);
            Glyph(g,56, 1,11,9,6,15,12,6,18,6,21,11,23,14,20,14,22,8,26,1,23);
            Glyph(g,56, 5,10,6,9,10,14,5,18);
            Glyph(g,72, 0,9,4,6,7,9,7,29,10,32,2,32,2,11);
            Glyph(g,72, 6,10,11,6,16,9,16,21,10,26,6,24,6,21,11,23,11,11,9,10,6,12);
            Glyph(g,89, 1,11,8,6,15,9,15,21,8,26,1,23);
            Glyph(g,105, 0,10,4,6,7,9,7,21,10,23,6,26,2,23,2,11);
            Glyph(g,105, 6,11,11,6,14,8,12,12,9,10,6,13);
            Glyph(g,120, 1,8,8,1,8,7,13,7,11,10,8,10,8,21,11,22,13,20,13,22,8,26,3,23,3,10,0,10);
            using(var b=new SolidBrush(Gray(9))){
                g.FillPolygon(b,new[]{new Point(43,12),new Point(46,10),new Point(49,12),new Point(49,23),new Point(43,21)});
                g.FillPolygon(b,new[]{new Point(62,9),new Point(66,14),new Point(62,17)});
                g.FillPolygon(b,new[]{new Point(95,9),new Point(99,11),new Point(99,23),new Point(95,21)});
            }
            g.Restore(s);
        }
        static void ShearWord(this Graphics g){
            using(var skew=new Matrix(1,0,-.065f,1,0,0))g.MultiplyTransform(skew);
        }
    }
}
