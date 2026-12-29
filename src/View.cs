using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace Vibeport {
    internal sealed class MenuColors:ProfessionalColorTable {
        public override Color ToolStripDropDownBackground {get{return Art.Gray(12);}}
        public override Color MenuBorder {get{return Art.Gray(93);}}
        public override Color MenuItemBorder {get{return Art.Gray(98);}}
        public override Color MenuItemSelected {get{return Art.Gray(46);}}
        public override Color MenuItemSelectedGradientBegin {get{return Art.Gray(46);}}
        public override Color MenuItemSelectedGradientEnd {get{return Art.Gray(28);}}
        public override Color SeparatorDark {get{return Art.Gray(58);}}
        public override Color SeparatorLight {get{return Art.Gray(18);}}
    }
    internal partial class MainWindow {
        const int W=900,H=682;
        float zoom=1, page, target, glow, press, entrance;
        int hot=-1,down=-1,focus=-1;
        bool keyboard;
        bool? motion;
        long timestamp;
        readonly float[] toggles=new float[8];
        readonly List<KeyValuePair<int,RectangleF>> hits=new List<KeyValuePair<int,RectangleF>>();
        readonly Dictionary<FontKey,Font> fonts=new Dictionary<FontKey,Font>();
        Bitmap waves,knot,stillKnot;
        float stillSize,stillAngle,stillZoom;
        void DropStill(){
            if(stillKnot!=null){stillKnot.Dispose();stillKnot=null;}
        }
        StringFormat leftFormat,centerFormat;
        StringFormat TextFormat(bool center){
            if(leftFormat==null)leftFormat=new StringFormat{Alignment=StringAlignment.Near,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
            if(!center)return leftFormat;
            if(centerFormat==null)centerFormat=new StringFormat(leftFormat){Alignment=StringAlignment.Center};
            return centerFormat;
        }
        readonly float[] over=new float[25],stones=new float[8];
        string mock="";
        double strike=-20,completed=-20,sceneTime=1.2;
        bool wasReady,wasOn;
        int mockPassed;
        bool On {get{return engine!=null || mock=="active" || mock=="joining";}}
        bool Testing {get{return checking || mock=="joining";}}
        bool Ready {get{return On && !Testing && settle==0 && (report!=null?report.All:mock=="active");}}
        bool Moving {get{
            if(!opts[6]||Light)return false;
            if(!motion.HasValue)motion=Animations();
            return motion.Value;
        }} 
        double Clock {get{return preview?sceneTime:Moving?time.Elapsed.TotalSeconds:1.2;}}
        float Hover(int id){return over[id];}
        bool Verified(int index){
            if(!On || settle>0)return false;
            if(mock=="joining")return index<mockPassed;
            var list=checking?(session!=null?session.Services:null):services;
            if(list==null)return mock=="active" && report==null;
            return index<list.Results.Length && System.Threading.Volatile.Read(ref list.Results[index])=="OK";
        }
        [DllImport("user32.dll")]static extern bool ReleaseCapture();
        [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
        [DllImport("user32.dll")]static extern bool SystemParametersInfo(uint code,uint param,out int result,uint options);
        static bool Animations(){
            int enabled;
            return !SystemParametersInfo(0x1042,0,out enabled,0) || enabled!=0;
        }
        void InitView(){
            Text="vibeport";
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Art.Gray(7);ForeColor=Color.White;
            FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
            DoubleBuffered=true;KeyPreview=true;
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if(!TrayLaunch(login,safe,opts[5]))PlaceWindow();
            entrance=preview?1:0;
            for(int i=0;i<opts.Length;i++)toggles[i]=opts[i]?1:0;
            if(preview)EnsureArt();
            AccessibleName="vibeport bağlantı yöneticisi";
        }
        void EnsureArt(){
            if(!Light&&waves==null)waves=Art.Waves(zoom);
            if(knot==null)knot=Art.Sculpture(Light?Math.Min(zoom,.7f):zoom);
        }
        void DropArt(){
            DropStill();
            if(waves!=null){waves.Dispose();waves=null;}
            if(knot!=null){knot.Dispose();knot=null;}
        }
        SolidBrush textBrush;
        void ClearFonts(){
            if(textBrush!=null){textBrush.Dispose();textBrush=null;}
            if(leftFormat!=null){leftFormat.Dispose();leftFormat=null;}
            if(centerFormat!=null){centerFormat.Dispose();centerFormat=null;}
            foreach(var f in fonts.Values)f.Dispose();
            fonts.Clear();
        }
        void SuspendDrawing(){
            frames.Stop();
            DropArt();
            hits.Clear();
            // A modal editor may still be borrowing a cached font.
            if(Enabled)ClearFonts();
        }
        void ReleaseView(){
            DropArt();ClearFonts();
        }
        internal Bitmap Preview(string mode,float scale){
            return Still(mode,scale,1.2,mode=="joining"?4:8,-1,1);
        }
        internal Bitmap Still(string mode,float scale,double seconds,int passed,int hover,float opened,float intensity=1){
            mock=mode;page=target=mode=="settings"?1:0;zoom=scale;sceneTime=seconds;mockPassed=passed;
            entrance=1;glow=opened*(mode=="joining"|| mode=="active"?1:0);
            for(int i=0;i<8;i++){stones[i]=Verified(i)?1:0;toggles[i]=opts[i]?1:0;}
            for(int j=0;j<over.Length;j++)over[j]=hover==j?intensity:0;
            var bmp=new Bitmap((int)(W*zoom),(int)(H*zoom));
            using(var g=Graphics.FromImage(bmp))Render(g);
            return bmp;
        }
        internal Bitmap MotionSample(double t,float scale){
            strike=1.0;completed=3.8;
            press=Art.Unit(1-(float)Math.Abs(t-.98)*10);
            float hover=Art.Unit((float)Math.Min(t-.25,1.35-t)*5);
            var bmp=Still(t<1?"home":t<3.8?"joining":"active",scale,t,
                Math.Min(8,(int)Math.Max(0,(t-1)*8/2.8)),4,Art.Unit(1-(float)Math.Exp((1-t)*5)),hover);
            strike=completed=-20;press=0;
            return bmp;
        }
        void RefreshClock(){
            if(!Visible || exiting || page==1 || WindowState==FormWindowState.Minimized)return;
            if(page==0 && Ready && warning=="")Invalidate(ClockArea());
            else if(page==0 && !Testing && report!=null && !QuickRetry && !Ready)Invalidate(new Rectangle(0,(int)(576*zoom),Width,Height-(int)(576*zoom)));
            else Invalidate();
        }
        Rectangle ClockArea(){return Rectangle.Ceiling(new RectangleF(686*zoom,614*zoom,180*zoom,36*zoom));}
        void Animate(bool frame=false){
            if(preview || exiting || !Visible || WindowState==FormWindowState.Minimized)return;
            var now=time.ElapsedMilliseconds;
            float dt=frames.Enabled?Math.Max(.001f,Math.Min(.06f,(now-timestamp)/1000f)):.008f;timestamp=now;
            bool animate=Moving;
            float speed=animate?1-(float)Math.Exp(-dt*20):1;
            bool buttonChanged=press!=(down==4?1:0)||over[4]!=((hot==4||keyboard&&focus==4)?1:0);
            bool local=frame && page==0 && target==0 && !keyboard && entrance>=1;
            if(On && !wasOn && animate)strike=Clock;
            wasOn=On;
            if(Ready && !wasReady && animate)completed=Clock;
            wasReady=Ready;
            entrance=animate?Math.Min(1,entrance+dt*4):1;
            AdvancePage(animate?1-(float)Math.Exp(-dt*16):1);
            if(page==1 && (waves!=null||knot!=null||stillKnot!=null))DropArt();
            glow=Toward(glow,On?1:0,animate?Math.Min(1,1-(float)Math.Exp(-dt*12)):1);
            press=Toward(press,down==4?1:0,speed);
            bool moving=false;
            for(int i=0;i<over.Length;i++){
                float goal=hot==i || (keyboard && focus==i)?1:0;
                if(i!=4 && goal!=over[i])local=false;
                over[i]=Toward(over[i],goal,speed);moving|=over[i]!=goal;
            }
            for(int i=0;i<8;i++){
                float goal=opts[i]?1:0;
                toggles[i]=Toward(toggles[i],goal,speed);
                float lit=Verified(i)?1:0;
                stones[i]=Toward(stones[i],lit,speed);moving|=stones[i]!=lit;

                moving|=toggles[i]!=goal;
            }
            if(local){
                Invalidate(Rectangle.Ceiling(new RectangleF(289*zoom,80*zoom,322*zoom,315*zoom)));
                if(buttonChanged)Invalidate(Rectangle.Ceiling(new RectangleF(312*zoom,498*zoom,276*zoom,68*zoom)));
            }
            else Invalidate();
            if(animate && (moving || page!=target || entrance<1 || press!=(down==4?1:0) ||
                (page<1 && (glow!=(On?1:0) || Clock-strike<.72 || Clock-completed<.7)))){
                if(frames.Interval!=15)frames.Interval=15;
                frames.Start();
            }else frames.Stop();
        }
        static float Toward(float x,float y,float f){return Math.Abs(y-x)<.006?y:x+(y-x)*f;}
        internal void AdvancePage(float amount){
            page=Toward(page,target,amount);
            if(target==0 && page<.5f)optionsPage=false;
        }
        void Page(bool setting){
            preferenceError="";
            if(!setting)ClearNote();
            if(setting)optionsPage=false;
            hits.Clear();
            target=setting?1:0;focus=setting?1:0;hot=-1;Cursor=Cursors.Default;Animate();
        }
        void Hit(int id,float x,float y,float w,float h){hits.Add(new KeyValuePair<int,RectangleF>(id,new RectangleF(x,y,w,h)));}
        int At(Point p){
            foreach(var h in hits)if(h.Value.Contains(p.X/zoom,p.Y/zoom))return h.Key;
            return -1;
        }
        void Act(int id){
            if(id==24){Extras();return;}
            if(id==9 || (id>=18 && id<=23))Option(id);
            else if(id==0 || id==1)Page(id==1);
            else if(id==2)WindowState=FormWindowState.Minimized;
            else if(id==3)Close();
            else if(id==4)Power();
            else if(id==5)ChooseTarget();
            else if(id==6)Quit();
            else if(id==7 && engine!=null && !checking && !changing && settle==0)refresh=1;
            else if(id>=10 && id<=17)Switch(id-10);
            else if(id==8)Maintenance();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            int next=At(e.Location);
            if(hot!=next){hot=next;Cursor=hot<0?Cursors.Default:Cursors.Hand;Animate();}
        }
        protected override void OnMouseLeave(EventArgs e){hot=-1;down=-1;Cursor=Cursors.Default;Animate();}
        protected override void OnMouseDown(MouseEventArgs e){
            if(e.Button!=MouseButtons.Left)return;
            keyboard=false;down=At(e.Location);focus=down;Animate();
            if(down<0 && e.Y<zoom*76 && !preview){ReleaseCapture();SendMessage(Handle,0xA1,(IntPtr)2,IntPtr.Zero);}
        }
        protected override void OnMouseUp(MouseEventArgs e){
            int id=At(e.Location);bool act=e.Button==MouseButtons.Left && down==id && id>=0;
            down=-1;Animate();if(act)Act(id);
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys k){
            if(k==Keys.F1 || k==(Keys.Control|Keys.I)){if(!preview)About();return true;}
            if(k==(Keys.Control|Keys.U)){if(!preview){Page(true);Option(9);focus=21;keyboard=true;Announce();CheckUpdates(false);Animate();}return true;}
            if(k==Keys.Escape){if(optionsPage && target==1)Option(9);else if(target==1)Page(false);else Close();return true;}
            if(k==(Keys.Control|Keys.Q)){Quit();return true;}
            if(k==(Keys.Control|Keys.Oemcomma)){Page(true);return true;}
            if(k==Keys.Tab || k==(Keys.Shift|Keys.Tab)){
                keyboard=true;
                int n=hits.Count;if(n==0)return true;
                int i=hits.FindIndex(h=>h.Key==focus);
                if(i<0 && k!=Keys.Tab)i=0;
                focus=hits[(i+n+(k==Keys.Tab?1:-1))%n].Key;Announce();Animate();return true;
            }
            if(k==Keys.Enter || k==Keys.Space){
                if(keyboard && focus>=0){
                    if(hits.Any(h=>h.Key==focus))Act(focus);
                }else if(page==0 && target==0)Act(4);
                return true;
            }
            return base.ProcessCmdKey(ref msg,k);
        }
        struct FontKey:IEquatable<FontKey>{
            readonly string family;
            readonly float signedSize;
            internal FontKey(string name,float size,bool bold){family=name;signedSize=bold?-size:size;}
            public bool Equals(FontKey key){return signedSize==key.signedSize&&family==key.family;}
            public override bool Equals(object value){return value is FontKey&&Equals((FontKey)value);}
            public override int GetHashCode(){return family.GetHashCode()^signedSize.GetHashCode();}
        }
        Font Face(string name,float size,bool bold){
            var id=new FontKey(name,size,bold);Font font;
            if(!fonts.TryGetValue(id,out font)){
                font=new Font(name,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);fonts.Add(id,font);
            }
            return font;
        }
        void TextLine(Graphics g,string text,float x,float y,float w,float h,float size,int shade,bool center=false,bool bold=false,string family="Segoe UI"){
            if(textBrush==null)textBrush=new SolidBrush(Art.Gray(shade));
            else textBrush.Color=Art.Gray(shade);
            g.DrawString(english && text!=host?Language.Translate(text):text,Face(family,size,bold),textBrush,new RectangleF(x,y,w,h),TextFormat(center));
        }
        static void Fill(Graphics g,int shade,float x,float y,float w,float h){
            using(var b=new SolidBrush(Art.Gray(shade)))g.FillRectangle(b,x,y,w,h);
        }
        protected override void OnPaintBackground(PaintEventArgs e){
            if(preview||(!exiting&&Visible&&WindowState!=FormWindowState.Minimized))base.OnPaintBackground(e);
        }
        protected override void OnPaint(PaintEventArgs e){
            if(!preview&&(exiting||!Visible||WindowState==FormWindowState.Minimized))return;
            if(page==0 && Ready && e.ClipRectangle==ClockArea()){
                var g=e.Graphics;
                g.ScaleTransform(zoom,zoom);
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                Fill(g,21,684,612,186,40);
                TextLine(g,Duration(),692,616,169,31,19,238,false,true);
                return;
            }
            Render(e.Graphics);
        }

        void Render(Graphics g){
            g.ScaleTransform(zoom,zoom);
            Fill(g,12,0,0,W+1,H+1);
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            var clip=g.VisibleClipBounds;
            if(page==0 && !keyboard && clip.Left>=285 && clip.Right<=615 && clip.Top>=78 && clip.Bottom<580 && hits.Count>0){
                if(clip.Top<395)Crest(g);
                if(clip.Top<495 && clip.Bottom>395 && g.IsVisible(new RectangleF(285,395,330,100)))Status(g);
                if(clip.Bottom>495)ButtonFace(g);
                return;
            }
            hits.Clear();
            Header(g);
            var pos=g.Save();
            if(page<.5f){
                g.TranslateTransform(-page*36,0);Home(g);
            }else{
                g.TranslateTransform((1-page)*36,0);Settings(g);
            }
            g.Restore(pos);
            if(page>0 && page<1)using(var b=new SolidBrush(Color.FromArgb((int)(255*Math.Sin(Math.PI*page)),12,12,12)))g.FillRectangle(b,0,78,W,H-78);
            if(keyboard){
                foreach(var item in hits)if(item.Key==focus){
                    var rect=item.Value;
                    using(var p=new Pen(Art.Gray(220)){DashStyle=DashStyle.Dot})g.DrawRectangle(p,rect.X+1,rect.Y+1,rect.Width-2,rect.Height-2);
                }
            }
            using(var outline=new Pen(Art.Gray(49)))g.DrawRectangle(outline,.5f,.5f,W-1.2f,H-1.2f);
        }

        void Header(Graphics g){
            Art.Wordmark(g,31,23,1.05f);
            Art.Box(g,317,15,266,47,23,23,42);
            Art.Box(g,321+129*page,19,258/2,39,19,50,68);
            for(int i=0;i<2;i++){
                int x=321+129*i;
                int shade=(int)(157+90*(i==0?1-page:page)+66*Hover(i));
                IconMark(g,i,x+24,38,.93f,shade,Hover(i));
                TextLine(g,i==0?"Bağlantı":"Ayarlar",x+41,18,84,40,15,shade,false,true);
                Hit(i,x,15,129,47);
                float h=Hover(2+i);int c=805+54*i;
                Art.Box(g,c-19,19,38,38,19,12+(int)(38*h));
                Art.Line(g,(int)(186+h*69),c-6,38-6*i,c+6,38+6*i,1.4f);
                if(i>0)Art.Line(g,(int)(186+h*69),c-6,44,c+6,32,1.4f);
                Hit(i+2,c-22,14,44,48);
            }
        }
        static readonly PointF[] ticks=MakeTicks();
        static PointF[] MakeTicks(){
            var pts=new PointF[128];
            for(int i=0;i<64;i++){
                float x=(float)Math.Cos(i*Math.PI/32),y=(float)Math.Sin(i*Math.PI/32);
                float outer=i%8==0?139:i%2==0?135:132;
                pts[2*i]=new PointF(129*x,129*y);pts[2*i+1]=new PointF(outer*x,outer*y);
            }
            return pts;
        }
        void Crest(Graphics g){
            var layer=g.Save();
            g.SmoothingMode=SmoothingMode.None;
            g.InterpolationMode=InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.CompositingMode=CompositingMode.SourceCopy;
            var bounds=g.VisibleClipBounds;
            EnsureArt();
            if(waves!=null){
            int half=waves.Width/2;
            if(bounds.Left<285)g.DrawImage(waves,new Rectangle(0,78,285,324),0,0,half,waves.Height,GraphicsUnit.Pixel);
            if(bounds.Right>615)g.DrawImage(waves,new Rectangle(615,78,285,324),half,0,half,waves.Height,GraphicsUnit.Pixel);
            }
            g.Restore(layer);
            var s=g.Save();g.TranslateTransform(450,240);
            if(!Light){
                using(var p=new Pen(Art.Gray(77)))for(int i=0;i<ticks.Length;i+=2)g.DrawLine(p,ticks[i],ticks[i+1]);
                Art.Star(g,218,0,-147,6);Art.Star(g,218,0,147,6);
                Art.Star(g,194,-147,0,6);Art.Star(g,194,147,0,6);
            }
            float h=Ease(Hover(4)),rise=(float)(Clock-strike),done=(float)(Clock-completed);
            float start=(Moving||preview)&&On?Art.Unit(1-rise/.72f):0;
            float success=(Moving||preview)&&Ready && done>=0?Art.Unit(1-done/.7f):0;
            if(success>0){
                float r=124+29*(1-success*success);
                using(var pen=new Pen(Color.FromArgb((int)(156*success),255,255,255),1.6f))g.DrawEllipse(pen,-r,-r,2*r,2*r);
            }
            for(int i=0;i<8;i++){
                if(!preview && (!Moving || !frames.Enabled))stones[i]=Verified(i)?1:0;
                float lit=stones[i];
                float angle=i*45-110;
                using(var p=new Pen(Art.Gray((int)(55+20*h+180*lit)),2+lit)){
                    p.StartCap=p.EndCap=LineCap.Round;
                    g.DrawArc(p,-121,-121,242,242,angle,40);
                }
            }
            if(start>0)using(var p=new Pen(Color.FromArgb((int)(240*Math.Sin(Math.PI*start)),255,255,255),2.5f)){
                p.StartCap=p.EndCap=LineCap.Round;
                g.DrawArc(p,-121,-121,242,242,-90+360*(1-Ease(start)),53);
            }
            float size=.91f+.065f*glow+.027f*h-.04f*press-.09f*(1-Ease(entrance))+.033f*(float)Math.Sin(success*Math.PI);
            float rotation=-15+6*h+9*glow+17*(float)Math.Sin(Math.PI*Ease(start))-9*(1-Ease(entrance));
            bool stable=page==0 && start==0 && success==0 && entrance==1 && press==0 && (glow==0||glow==1) && (h==0||h==1);
            if(stable&&!Light){
                int r=(int)Math.Ceiling(104*zoom);
                if(stillKnot==null||stillZoom!=zoom||stillSize!=size||stillAngle!=rotation){
                    DropStill();
                    stillKnot=new Bitmap(2*r,2*r,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
                    using(var cache=Graphics.FromImage(stillKnot)){
                        cache.TranslateTransform(r,r);
                        DrawKnot(cache,size*zoom,rotation);
                    }
                    stillZoom=zoom;stillSize=size;stillAngle=rotation;
                }
                g.SmoothingMode=SmoothingMode.None;
                g.ResetTransform();
                g.DrawImageUnscaled(stillKnot,(int)Math.Round(450*zoom)-r,(int)Math.Round(240*zoom)-r);
            }else DrawKnot(g,size,rotation);
            g.Restore(s);
        }
        void DrawKnot(Graphics g,float size,float angle){
            g.ScaleTransform(size,size);
            g.RotateTransform(angle);
            g.SmoothingMode=SmoothingMode.None;
            g.InterpolationMode=InterpolationMode.Bilinear;
            g.DrawImage(knot,-105,-105,210,210);
        }
        void Home(Graphics g){
            Crest(g);
            Status(g);
            ButtonFace(g);
            if(page==0)Hit(4,328,503,244,56);
            Footer(g);
        }
        static float Ease(float t){return t*t*(3-2*t);}
        void Status(Graphics g){
            bool start=On && !Testing && report==null && !preview;
            string heading=On?(settle>0?"Ağ yenileniyor":Testing || start?"Bağlanıyor":QuickRetry?"Tekrar sınanacak":report!=null && !report.All?"Test başarısız":"Bağlantı etkin"):
                PendingStatus(requested,retries,"Bağlantı kapalı");
            string sub=warning!=""?warning:On?(Testing?(preview?mockPassed+"/8 hizmet doğrulandı":session.Progress):report!=null&&!report.All?
                report.Issue+(services!=null && !services.Complete?"":"  ·  "+host):start?"Güvenli bağlantı hazırlanıyor":
                services!=null?services.Summary+"  ·  DNS ve TLS testi başarılı":mock=="active"?"8/8 hizmet doğrulandı  ·  DNS ve TLS testi başarılı":host+" için DNS ve TLS testi başarılı"):"Tüm uygulamalar için bağlantıyı başlat";
            if(QuickRetry && warning=="")sub+="  ·  "+refresh+" sn sonra yeniden denenecek";
            if(On && opts[3] && !Testing && report!=null && report.All && services!=null && warning=="")sub+="  ·  TCP tercihi açık";

            TextLine(g,heading,20,389,860,58,38,248,true,true,"Segoe UI Semibold");
            if(warning=="" && report!=null && !report.All && !Testing && !QuickRetry && settle==0 && !changing){
                sub+=(sub.Contains("\n")?"   ·   ":"\n")+Both("Yeniden sınamak için TLS kartına tıkla.","Click the TLS card to retry.");
            }
            int split=sub.IndexOf('\n');
            if(split>=0 && warning==""){
                TextLine(g,sub.Substring(0,split),26,446,848,23,14,210,true);
                TextLine(g,sub.Substring(split+1),26,469,848,21,14,172,true);
            }else TextLine(g,sub,26,447,848,32,16,warning==""?174:235,true);
        }
        void ButtonFace(Graphics g){
            bool stop=On||requested;
            float h=Ease(Hover(4)),w=244+8*h-7*press;
            var s=g.Save();g.TranslateTransform(450,531+2*press);
            Art.Box(g,-w/2-4,-32,w+8,64,32,12,48+(int)(58*h));
            Art.Box(g,-w/2,-28,w,56,28,stop?30+(int)(22*h):236+(int)(19*h-16*press),stop?68+(int)(62*h):-1);
            int ink=stop?246:12;
            TextLine(g,stop?"Bağlantıyı kes":"Bağlan",-w/2,-29,w,56,18,ink,true,true,"Segoe UI Semibold");
            g.Restore(s);
        }
        long displaySecond=-1;
        string displayTime;
        string Duration(){
            if(!On)return "00:00:00";
            var elapsed=preview?TimeSpan.FromSeconds(strike>=0?Math.Max(0,sceneTime-strike):4712):up.Elapsed;
            long second=elapsed.Ticks/TimeSpan.TicksPerSecond;
            if(second!=displaySecond){
                displayTime=((int)elapsed.TotalHours).ToString("D2")+elapsed.ToString(@"\:mm\:ss");
                displaySecond=second;
            }
            return displayTime;
        }
        void Footer(Graphics g){
            for(int i=0;i<3;i++){
                float h=i==1&&On&&!Testing&&settle==0&&!changing?Ease(Hover(7)):0;
                Art.Box(g,32+282*i,584,272,74,18,21+(int)(12*h),40+(int)(35*h));
            }
            string dns=On?(Testing || (report==null && !preview)?"Denetleniyor":report!=null?report.Via:mock=="active"?"Cloudflare":dnsActive?"Denetleniyor":"Windows"):(opts[0]?"Otomatik":"Windows");
            string latency=On?(Testing?"Sınanıyor":report!=null && report.Secure?report.Millis+" ms":mock=="active"?"87 ms":"—"):"—";
            string duration=Duration();
            Metric(g,74,"DNS",dns,9);
            Metric(g,365,"TLS bağlantısı",latency,7);
            Metric(g,653,"Çalışma süresi",duration,18);
            if(page==0 && On && !Testing && settle==0 && !changing)Hit(7,313,583,274,76);
        }

        void Metric(Graphics g,int x,string label,string value,int id){
            float h=id==7 && On && !Testing && settle==0 && !changing?Hover(7):0;
            
            IconMark(g,id,x+10,620,1.22f,(int)(174+81*h),h);
            TextLine(g,label,x+39,593,166,23,14,166);
            TextLine(g,value,x+39,616,169,31,19,238,false,true);
            if(id==7 && On && !Testing && settle==0 && !changing)IconMark(g,17,x+179,620,.91f,153+(int)(100*h),h);
        }
        static void IconMark(Graphics g,int id,float x,float y,float scale,int shade,float h){
            var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(scale,scale);
            using(var p=new Pen(Art.Gray(shade),1.45f)){
                p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                if(id==1 || id==17)g.RotateTransform(h*(id==1?48:180));
                switch(id){
                    case 0:
                        g.RotateTransform(-45+10*h);g.DrawArc(p,-10,-4,11,8,45,270);
                        g.DrawArc(p,-1,-4,11,8,225,270);g.DrawLine(p,-4,0,4,0);break;
                    case 1:
                        for(int i=0;i<8;i++){g.RotateTransform(45);g.DrawLine(p,0,-6.5f,0,-9);}
                        Art.Circle(g,shade,0,0,6.7f,1.4f);Art.Circle(g,shade,0,0,2.3f,1.4f);break;
                    case 9:case 13:
                        Art.Circle(g,shade,0,0,9,1.35f);g.DrawEllipse(p,-4,-9,8,18);
                        g.DrawLine(p,-9,0,9,0);if(id==9){g.DrawLine(p,-7,-5,7,-5);g.DrawLine(p,-7,5,7,5);}break;
                    case 7:Art.Trace(g,shade,1.6f,-11,1,-6,1,-3,-7,1,8,5,-3,7,1,11,1);break;
                    case 18:Art.Circle(g,shade,0,0,9,1.35f);g.DrawLine(p,0,-6,0,0);g.DrawLine(p,0,0,4,2);break;
                    case 10:
                        Art.Trace(g,shade,1.4f,0,-10,-8,-7,-7,3,-4,7,0,10,4,7,7,3,8,-7,0,-10);
                        Art.Diamond(g,shade,0,0,2.4f,5.5f);break;
                    case 11:
                        for(int j=-1;j<=1;j+=2){g.DrawBezier(p,-8,0,2,0,-3,7*j,8,7*j);Art.Diamond(g,shade,8,7*j,2.7f,2.7f);}break;
                    case 12:for(int i=-1;i<2;i++)Art.Trace(g,shade,1.4f,-9,i*6,-1,i*6,2,i*6-2,9,i*6-2);
                        Art.Diamond(g,shade,3,0,3,5);break;
                    case 14:for(int i=-1;i<=0;i++)for(int j=-1;j<=0;j++)g.DrawRectangle(p,1+i*10,1+j*10,7,7);break;
                    case 15:g.DrawRectangle(p,-9,-7,14,11);g.DrawRectangle(p,-4,-2,14,11);break;
                    case 16:Art.Star(g,shade,-2,1,10);Art.Star(g,shade,6,-6,5);Art.Star(g,shade,7,6,3);break;
                    case 17:g.DrawArc(p,-8,-8,16,16,-70,282);Art.Trace(g,shade,1.6f,-7,-9,-7,-4,-2,-4);break;
                }
            }
            g.Restore(state);
        }
        static readonly string[] names={"Şifreli DNS","Ek bölme","Uyumluluk modu","TCP tercihi","Windows ile başlat","Arka planda çalış","Hareket efektleri","Yeniden bağlan"};
        static readonly string[] info={"Cloudflare ve Google, ardından sistem DNS’i","TLS başlangıcını küçük parçalara ayır","Hata durumunda ek profilleri dene","QUIC v1 yerine TCP bağlantısını dene","Oturum açıldığında bağlanmayı dene","Kapatınca sistem tepsisine küçült","Geçişler ve bağlantı animasyonu","Kesinti sonrasında otomatik olarak sına"};
        internal Form TargetWindow(){
            float z=zoom;
            Func<int,int,int,int,Rectangle> at=(x,y,w,h)=>Rectangle.Round(new RectangleF(x*z,y*z,w*z,h*z));
            var dialog=new Form{Text=L("Alan adı testi"),BackColor=Art.Gray(10),ForeColor=Color.White,
                AutoScaleMode=AutoScaleMode.None,Font=Face("Segoe UI",15*z,false),ClientSize=at(0,0,474,270).Size,
                FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent};
            var desc=new Label{ForeColor=Art.Gray(188),Text=L("Sınamak istediğin alan adını gir. Varsayılan adresi kullanmak için alanı boş bırak."),Bounds=at(30,83,416,47)};
            var field=new TextBox{Text=host,AccessibleName=L("Test adresi"),Bounds=at(43,145,388,30),
                Font=Face("Segoe UI",17*z,true),BackColor=Art.Gray(26),ForeColor=Color.White,BorderStyle=BorderStyle.None};
            var ok=PanelButton(L(engine==null?"Kaydet":"Şimdi sına"),true,delegate{});ok.Bounds=at(290,201,154,41);
            var cancel=PanelButton(L("Vazgeç"),false,delegate{});cancel.Bounds=at(30,201,118,41);cancel.DialogResult=DialogResult.Cancel;
            field.GotFocus+=(s,e)=>dialog.Invalidate();field.LostFocus+=(s,e)=>dialog.Invalidate();
            dialog.Paint+=(s,e)=>{
                var g=e.Graphics;g.ScaleTransform(z,z);g.SmoothingMode=SmoothingMode.AntiAlias;
                g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                using(var p=new Pen(Art.Gray(104)))g.DrawRectangle(p,.5f,.5f,472.9f,268.9f);
                
                TextLine(g,"Alan adı testi",46,13,382,51,27,241,true,false,"Segoe UI Semibold");
                Art.Line(g,67,30,67,444,67);
                Fill(g,26,30,134,414,45);
                Art.Line(g,field.Focused?233:100,30,179,444,179);
            };
            ok.Click+=(s,e)=>{
                string value=Health.Normalize(field.Text);
                if(value==null){desc.Text=L("Geçerli bir alan adı gir. Örneğin example.com yazabilirsin.");field.Focus();return;}
                host=value;dialog.DialogResult=DialogResult.OK;
            };
            dialog.Controls.AddRange(new Control[]{field,desc,ok,cancel});dialog.AcceptButton=ok;dialog.CancelButton=cancel;
            return dialog;
        }
        void Settings(Graphics g){
            if(optionsPage){Options(g);return;}
            Art.Box(g,660,99,201,41,20,29+(int)(22*Hover(24)),56);
            TextLine(g,Both("Ek seçenekler","More options"),660,99,201,41,15,236,true,true);
            if(page==1)Hit(24,660,99,201,41);
            for(int c=0;c<2;c++){
                int left=39+421*c;
                Art.Star(g,200,left+13,121,11);
                TextLine(g,c==0?"Ağ":"Uygulama",left+33,96,300,49,27,246,false,true);
                Art.Box(g,left,158,401,320,19,22,43);
            }
            for(int i=0;i<8;i++){
                int x=i<4?39:460,y=158+(i%4)*80;
                float h=Ease(Hover(10+i)),m=Ease(toggles[i]);
                if(i%4>0)Art.Line(g,44,x+19,y,x+382,y);
                if(h>0)Art.Box(g,x+5,y+5,391,70,14,(int)(22+14*h),-1);
                IconMark(g,10+i,x+29,y+40,1.02f+.06f*h,(int)(174+81*h),h);
                TextLine(g,names[i],x+52,y+12,267,30,16,235,false,true);
                TextLine(g,info[i],x+52,y+41,279,24,13.5f,168);
                Art.Box(g,x+337,y+28,44,24,12,65+(int)(178*m));
                Art.Dot(g,(int)(195-175*m),x+349+20*m,y+40,down==10+i?7.5f:9);
                if(page==1)Hit(10+i,x+2,y+1,397,78);
            }
            Art.Box(g,39,494,822,68,19,22,43);
            IconMark(g,9,69,528,1.1f,195,0);
            TextLine(g,"Test adresi",92,502,434,24,14,174);
            TextLine(g,host,92,525,481,29,17,245,false,true);
            Art.Box(g,630,506,209,44,22,37+(int)(23*Hover(5)),61);
            TextLine(g,"Alan adı testi",630,506+(down==5?2:0),209,44,15,241,true,true);
            Art.Box(g,39,612,202,46,23,27+(int)(27*Hover(9)),54);
            TextLine(g,"Dil ve gizlilik",39,612,202,46,15,232,true,true);
            if(page==1)Hit(9,39,612,202,46);
            string note=maintenanceNote;
            if(note!=""){
                float width=Math.Min(822,Math.Max(260,g.MeasureString(L(note),Face("Segoe UI",14,false)).Width+44));
                Art.Box(g,(W-width)/2,571,width,32,16,27,56);
                TextLine(g,note,(W-width)/2+12,571,width-24,32,14,232,true);
            }
            TextLine(g,"vibeport "+DisplayVersion(Updates.Current),267,612,220,46,14,166);
            TextLine(g,"Bakım",542,612,114,46,15,170+(int)(85*Hover(8)),true,true);
            TextLine(g,"Tamamen çık",696,612,155,46,15,193+(int)(62*Hover(6)),true,true);
            if(page==1){Hit(5,630,506,209,44);Hit(8,542,612,114,46);Hit(6,696,612,155,46);}
        }
    }
}
