using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Reflection;
using System.IO;

sealed class Board : Form {
    readonly Bitmap background, digits;
    Bitmap frame;
    static Bitmap LoadAsset(string name){
        using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using(Image img=Image.FromStream(s)) return new Bitmap(img);
    }
    public Board(){
        background=LoadAsset("structure.png");
        digits=LoadAsset("numbers.png");
        DoubleBuffered=true;
        FormBorderStyle=FormBorderStyle.None;
        StartPosition=FormStartPosition.Manual;
        BackColor=Color.Black;
        TopMost=true;
        Text="무사고 경과일";
        KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape) Close();};
    }
    public void Display(int count){
        if(frame!=null) frame.Dispose();
        frame=new Bitmap(background);
        using(Graphics g=Graphics.FromImage(frame)){
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.FillRectangle(Brushes.Black,273,253,374,125);
            string value=count.ToString();
            int[] centers={200,551,890,1231,1577};
            int step=value.Length==4?91:103;
            for(int i=0;i<value.Length;i++){
                int n=value[i]-'0';
                int cx=460+(2*i-value.Length+1)*step/2;
                int cy=n<5?264:616;
                g.DrawImage(digits,new Rectangle(cx-step/2,253,step,125),
                    new Rectangle(centers[n%5]-150,cy-154,300,308),GraphicsUnit.Pixel);
            }
        }
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        if(frame==null)return;
        double scale=Math.Min(ClientSize.Width/(double)frame.Width,ClientSize.Height/(double)frame.Height);
        int w=(int)Math.Round(frame.Width*scale), h=(int)Math.Round(frame.Height*scale);
        e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
        e.Graphics.DrawImage(frame,(ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);
    }
    protected override void Dispose(bool disposing){
        if(disposing){if(frame!=null)frame.Dispose(); background.Dispose(); digits.Dispose();}
        base.Dispose(disposing);
    }
}

