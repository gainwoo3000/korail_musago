using System.IO;

using System;
using System.Drawing;
using System.Windows.Forms;
using System.Globalization;

class Musago : Form {
    DateTime today = DateTime.Today;
    DateTime first, month;
    readonly Color ink = Color.FromArgb(22,45,74), blue = Color.FromArgb(0,95,175);
    readonly Button[] cells = new Button[42];
    readonly TextBox days = new TextBox();
    Label summary, heading;
    Button prev, next;
    bool updating;
    DateTime Earliest { get { return today.AddDays(-999); } }
    static DateTime MonthOf(DateTime d) { return new DateTime(d.Year,d.Month,1); }
    Label Caption(string s,int x,int y,int w,int h,float size,bool bold) {
        Label l=new Label {Text=s, Bounds=new Rectangle(x,y,w,h),TextAlign=ContentAlignment.MiddleCenter,
            Font=new Font("Malgun Gothic",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel)};
        Controls.Add(l); return l;
    }
    Button MakeButton(string s,int x,int y,int w,int h) {
        Button b=new Button {Text=s,Bounds=new Rectangle(x,y,w,h),FlatStyle=FlatStyle.Flat,BackColor=Color.White,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;
        b.FlatAppearance.MouseOverBackColor=Color.FromArgb(219,235,251);
        Controls.Add(b); return b;
    }
    Musago(string path) {
        file=path;
        Font=new Font("Malgun Gothic",16,GraphicsUnit.Pixel);
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        Text="무사고 일수 설정";
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
        ClientSize=new Size(504,650); BackColor=Color.White; ForeColor=ink;
        summary=Caption("",0,0,504,66,17,true);
        summary.BackColor=ink; summary.ForeColor=Color.White;
        prev=MakeButton("◀",28,79,48,38);
        next=MakeButton("▶",428,79,48,38);
        prev.AccessibleName="이전 달"; next.AccessibleName="다음 달";
        prev.Click+=delegate {month=month.AddMonths(-1); DrawMonth();};
        next.Click+=delegate {month=month.AddMonths(1); DrawMonth();};
        heading=Caption("",100,79,304,38,21,true);
        for(int i=0;i<7;i++) Caption("일월화수목금토"[i].ToString(),28+i*64,122,64,32,14,true).ForeColor=DayColor(i);
        for(int i=0;i<42;i++){
            Button b=cells[i]=MakeButton("",30+i%7*64,156+i/7*42,60,39);
            b.Click+=delegate {SetDate((DateTime)b.Tag,true);};
        }
        Button reset=MakeButton("오늘로 설정",330,412,146,34); reset.ForeColor=blue;
        reset.Click+=delegate {SetDate(today,true);};
        Caption("",28,453,448,1,12,false).BackColor=Color.Gainsboro;
        Caption("수동으로 설정",28,474,150,48,17,true).TextAlign=ContentAlignment.MiddleLeft;
        Caption("무사고",164,474,68,48,17,false);
        days.MaxLength=4;
        days.Font=new Font("Malgun Gothic",23,FontStyle.Bold,GraphicsUnit.Pixel);
        days.ForeColor=blue; days.TextAlign=HorizontalAlignment.Center;
        days.SetBounds(236,479,93,40); days.AccessibleName="무사고 일수";
        Controls.Add(days);
        Caption("일",329,474,32,48,17,false);
        Button up=MakeButton("▲",365,474,52,48);
        Button down=MakeButton("▼",424,474,52,48);
        foreach(Button b in new Button[]{up,down}){
            b.BackColor=Color.AliceBlue; b.ForeColor=blue;
            b.Font=new Font("Malgun Gothic",24,GraphicsUnit.Pixel);
        }
        up.Click+=delegate{Step(1);}; down.Click+=delegate{Step(-1);};
        days.Enter+=delegate {days.SelectAll();};
        days.KeyPress+=delegate(object o,KeyPressEventArgs e){e.Handled=!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar);};
        days.TextChanged+=delegate {
            int n;
            if(!updating && int.TryParse(days.Text,out n) && n>=1 && n<=1000)
                SetDate(today.AddDays(1-n),false);
        };
        days.KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.KeyCode==Keys.Enter || e.KeyCode==Keys.Up || e.KeyCode==Keys.Down){
                e.SuppressKeyPress=true; Step(e.KeyCode==Keys.Enter?0:e.KeyCode==Keys.Up?1:-1);
            }
        };
        days.Validated+=delegate {Commit();};
        Button run=MakeButton("실행",28,539,150,52);
        run.BackColor=blue; run.ForeColor=Color.White;
        run.FlatAppearance.MouseOverBackColor=ink;
        run.Font=new Font("Malgun Gothic",20,FontStyle.Bold,GraphicsUnit.Pixel);
        run.Click+=delegate{Launch();};
        Caption("ESC를 누르면 전체 화면이 종료됩니다.",182,539,309,52,15,true).ForeColor=Color.Firebrick;
        CheckBox auto=new CheckBox{Text="컴퓨터 실행시 자동 시작",Bounds=new Rectangle(28,600,440,40)};
        Controls.Add(auto);
        string shortcut=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),AppName+".lnk");
        auto.Checked=File.Exists(shortcut);
        auto.Click+=delegate{
            try{
                SaveDate();
                if(auto.Checked){
                    CreateShortcut(shortcut);
                }else File.Delete(shortcut);
            }catch(Exception ex){auto.Checked=File.Exists(shortcut); MessageBox.Show("자동 시작 설정 실패\n"+ex.Message);}
        };
        try{            DateTime saved;
            if(File.Exists(file) && DateTime.TryParseExact(File.ReadAllText(file),"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out saved))
                first=saved;
            else first=today;
        }catch(Exception ex){MessageBox.Show(ex.Message);first=today;}
        SetDate(Clamp(first),true);
        SaveDate();
        timer.Interval=3000;
        timer.Tick+=delegate{RefreshDate(DateTime.Today);};
        timer.Start();
        FormClosing+=delegate{timer.Stop();timer.Dispose();Commit();SaveDate();};
    }
    static void CreateShortcut(string shortcut){                    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                    dynamic link=shell.CreateShortcut(shortcut);
                    link.TargetPath=Application.ExecutablePath;
                    link.WorkingDirectory=Application.StartupPath;
                    link.Arguments="--auto";
                    link.Save();
                    if(!File.Exists(shortcut))throw new IOException("바로가기를 만들 수 없습니다.");
    }
    const string AppName="KorailMusago";
    readonly string file;
    readonly Timer timer=new Timer();
    Board board;
    bool warned;
    void SaveDate(){
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string tmp=file+".tmp";
            File.WriteAllText(tmp,first.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture));
            if(File.Exists(file)) File.Replace(tmp,file,null);
            else File.Move(tmp,file);
        }catch(Exception ex){if(!warned){warned=true;MessageBox.Show("시작일 저장 실패\n"+ex.Message);}}
    }
    DateTime Clamp(DateTime d){return d< Earliest?Earliest:d>today?today:d;}
    void RefreshDate(DateTime date){
        if(today==date)return;
        today=date;
        SetDate(Clamp(first),true);
        if(board!=null)board.Display((today-first).Days+1);
    }
    void Launch(){
        Commit(); RefreshDate(DateTime.Today); SaveDate();
        using(board=new Board()){
            board.Bounds=Screen.FromControl(this).Bounds;
            if(Opacity==0)board.Opacity=0;
            board.Display((today-first).Days+1);
            Hide();
            try{board.ShowDialog();}
            finally{board=null;Show();Activate();}
        }
    }
    void Step(int delta){
        Commit(); SetDate(Clamp(first.AddDays(-delta)),true); days.SelectAll();
    }
    void Commit(){
        int n;
        if(!int.TryParse(days.Text,out n)) n=(today-first).Days+1;
        SetDate(today.AddDays(1-Math.Max(1,Math.Min(1000,n))),true);
    }
    Color DayColor(int i){return i==0?Color.Firebrick:i==6?blue:ink;}
    void SetDate(DateTime d,bool sync){
        bool changed=first!=d;
        first=d; month=MonthOf(d);
        if(changed)SaveDate();
        int n=(today-d).Days+1;
        summary.Text=d.ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)+" 을 1일로 설정합니다. (현재 무사고: "+n+"일)";
        if(sync){
            updating=true;  days.Text=n.ToString(); updating=false;
        }
        DrawMonth();
    }
    void DrawMonth(){
        heading.Text=month.Year+"년 "+month.Month+"월";
        prev.Enabled=month>MonthOf(Earliest); next.Enabled=month<MonthOf(today);
        for(int i=0;i<42;i++){
            DateTime d=month.AddDays(i-(int)month.DayOfWeek);
            Button b=cells[i]; b.Visible=d.Month==month.Month;
            b.Enabled=d>=Earliest && d<=today;
            b.Tag=d; b.Text=d.Day.ToString();
            b.BackColor=d==first?blue:d==today?Color.AliceBlue:Color.White;
            b.FlatAppearance.MouseOverBackColor=d==first?blue:Color.FromArgb(219,235,251);
            b.ForeColor=d==first?Color.White:DayColor(i%7);
        }
    }
    [STAThread] static int Main(string[] args){
        try{return RunProgram(args);}catch(Exception ex){MessageBox.Show(ex.Message);return 98;}}
    static int RunProgram(string[] args){Application.EnableVisualStyles();
        bool test=Array.IndexOf(args,"--test")>=0;
        string path=test?Path.GetTempFileName():Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),AppName,"start.txt");
        using(Musago f=new Musago(path)){
            if(test){
                DateTime now=f.today;
                f.days.Text="123"; f.Commit();
                using(Musago restored=new Musago(path)){
                    if(restored.days.Text!="123")return 1;
                    restored.RefreshDate(now.AddDays(4));
                    if(restored.days.Text!="127")return 2;
                    restored.timer.Dispose();
                }
                f.Step(-1); if(f.days.Text!="122")return 3;
                f.days.Text="1000"; f.Step(1); if(f.days.Text!="1000")return 4;
                using(Board view=new Board()){
                    view.ClientSize=new Size(922,614);
                    foreach(int n in new int[]{1,234,567,890,1000}){
                        view.Display(n);
                        using(Bitmap bmp=new Bitmap(922,614)){
                            view.DrawToBitmap(bmp,view.ClientRectangle);
                            if(bmp.GetPixel(20,20).ToArgb()==Color.Black.ToArgb())return 5;
                            if(Array.IndexOf(args,"--preview")>=0)bmp.Save("check"+n+".png",System.Drawing.Imaging.ImageFormat.Png);
                        }
                    }
                }
                f.Opacity=0; f.ShowInTaskbar=false; f.Show();
                f.BeginInvoke(new MethodInvoker(delegate{
                    f.board.GetType().GetMethod("OnKeyDown",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(f.board,new object[]{new KeyEventArgs(Keys.Escape)});
                }));
                f.Launch();
                if(!f.Visible || f.board!=null)return 6;
                f.timer.Dispose(); File.Delete(path);
                if(Array.IndexOf(args,"--shortcut-test")>=0){
                    try{
                        CreateShortcut(path+".lnk");
                        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                        dynamic link=shell.CreateShortcut(path+".lnk");
                        if(link.Arguments!="--auto" || link.TargetPath!=Application.ExecutablePath)return 7;
                        File.Delete(path+".lnk");
                    }catch{return 8;}
                }
            }else{
                if(Array.IndexOf(args,"--auto")>=0)f.Shown+=delegate{f.BeginInvoke(new MethodInvoker(f.Launch));};
                Application.Run(f);
            }
        }
        return 0;
    }
}






