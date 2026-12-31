using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Reflection;
using System.IO;
using System.Runtime.InteropServices;

sealed class Board : Form {
    readonly Bitmap background, digits;
    Bitmap frame;
    static Bitmap LoadAsset(string name){
        using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using(Image img=Image.FromStream(s)) return new Bitmap(img);
    }
    readonly Timer keepAbove=new Timer{Interval=500};
    readonly bool pip;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    readonly bool lockRatio;
    public Board(bool floating=false,bool preserve=true){
        pip=floating;
        lockRatio=pip && preserve;
        if(pip){
            MinimumSize=new Size(210,140);
            keepAbove.Tick+=delegate{
                // HWND_TOPMOST, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE
                if(Visible && !ContainsFocus) SetWindowPos(Handle,new IntPtr(-1),0,0,0,0,0x13);
            };
            Shown+=delegate{keepAbove.Start();};
        }
        background=LoadAsset("structure.png");
        digits=LoadAsset("numbers.png");
        // Scaling moves every pixel, including the old letterbox edges.
        SetStyle(ControlStyles.ResizeRedraw | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.Opaque, true);
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        BackColor=Color.Black;
        TopMost=true;
        Text="무사고 경과일";
        KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape) Close();};
    }
    protected override void WndProc(ref Message m){
        base.WndProc(ref m);
        if(lockRatio && m.Msg==0x214){ // WM_SIZING
            int edge=m.WParam.ToInt32();
            int[] box=new int[4];
            Marshal.Copy(m.LParam,box,0,4);
            int w=box[2]-box[0], h=box[3]-box[1];
            double ratio=background.Width/(double)background.Height;
            bool vertical=edge==3 || edge==6 ||
                (edge>=4 && Math.Abs(h-Height)*ratio>Math.Abs(w-Width));
            if(vertical){
                h=Math.Max(MinimumSize.Height,h);
                w=(int)Math.Round(h*ratio);
            }else{
                w=Math.Max(MinimumSize.Width,w);
                h=(int)Math.Round(w/ratio);
            }
            if(edge==1 || edge==4 || edge==7)box[0]=box[2]-w;
            else box[2]=box[0]+w;
            if(edge>=3 && edge<=5)box[1]=box[3]-h;
            else box[3]=box[1]+h;
            Marshal.Copy(box,0,m.LParam,4);
            m.Result=new IntPtr(1);
            return;
        }
        if(!pip || m.Msg!=0x84 || m.Result.ToInt32()!=1)return;
        // Map the frameless window edges to native Windows resize handles.
        int pos=unchecked((int)m.LParam.ToInt64());
        Point p=PointToClient(new Point((short)pos,(short)(pos>>16)));
        int x=p.X<9?0:p.X>=ClientSize.Width-9?2:1;
        int y=p.Y<9?0:p.Y>=ClientSize.Height-9?2:1;
        int[] hit={13,12,14,10,2,11,16,15,17};
        m.Result=new IntPtr(hit[y*3+x]);
    }
    public Rectangle FitPip(Rectangle area, Rectangle saved){
        bool restore=!saved.IsEmpty;
        if(restore && !lockRatio)return saved;
        double scale=restore
            ? Math.Min(saved.Width/(double)background.Width,saved.Height/(double)background.Height)
            : Math.Min(0.5,Math.Min((area.Width-36.0)/background.Width,(area.Height-36.0)/background.Height));
        scale=Math.Max(scale,Math.Max(MinimumSize.Width/(double)background.Width,MinimumSize.Height/(double)background.Height));
        int w=(int)Math.Round(background.Width*scale), h=(int)Math.Round(background.Height*scale);
        int x=restore?saved.Left+(saved.Width-w)/2:area.Right-w-18;
        int y=restore?saved.Top+(saved.Height-h)/2:area.Bottom-h-18;
        return new Rectangle(Math.Max(area.Left,Math.Min(x,area.Right-w)),
                             Math.Max(area.Top,Math.Min(y,area.Bottom-h)),w,h);
    }
    public void Display(DateTime start, DateTime today){
        int count=(today.Date-start.Date).Days+1;
        if(frame!=null) frame.Dispose();
        frame=new Bitmap(background);
        using(Graphics g=Graphics.FromImage(frame)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.FillRectangle(Brushes.Black,273,253,374,125);
            string value=count.ToString();
            int[] centers={200,551,890,1231,1577};
            int step=Math.Min(103,364/value.Length);
            for(int i=0;i<value.Length;i++){
                int n=value[i]-'0';
                int cx=460+(2*i-value.Length+1)*step/2;
                int cy=n<5?264:616;
                g.DrawImage(digits,new Rectangle(cx-step/2,253,step,125),
                    new Rectangle(centers[n%5]-150,cy-154,300,308),GraphicsUnit.Pixel);
            }
            // Render the date and counter from the same day-one value.
            string label="시작일: "+start.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using(GraphicsPath strip=new GraphicsPath())
            using(Font font=new Font("Malgun Gothic",26,FontStyle.Bold,GraphicsUnit.Pixel))
            using(StringFormat format=new StringFormat()){
                strip.AddArc(299,567,38,38,90,180);
                strip.AddArc(585,567,38,38,270,180);
                strip.CloseFigure();
                g.FillPath(Brushes.White,strip);
                format.Alignment=format.LineAlignment=StringAlignment.Center;
                format.FormatFlags=StringFormatFlags.NoWrap;
                g.DrawString(label,font,Brushes.Red,new RectangleF(299,566,324,39),format);
            }
        }
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        e.Graphics.Clear(BackColor);
        if(frame==null || ClientSize.Width<=0 || ClientSize.Height<=0)return;
        double scale=Math.Min(ClientSize.Width/(double)frame.Width,ClientSize.Height/(double)frame.Height);
        int w=(int)Math.Round(frame.Width*scale), h=(int)Math.Round(frame.Height*scale);
        if(pip){
            w=ClientSize.Width; h=ClientSize.Height;
        }
        e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(frame,(ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);
    }
    protected override void Dispose(bool disposing){
        if(disposing){keepAbove.Dispose();if(frame!=null)frame.Dispose(); background.Dispose(); digits.Dispose();}
        base.Dispose(disposing);
    }
}


