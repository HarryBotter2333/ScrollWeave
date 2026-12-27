using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace ScrollWeave {
public static class Program {
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
    [STAThread] public static void Main() {
        SetProcessDPIAware();Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Studio());
    }
    public static Bitmap Grab(Rectangle r) {
        var b=new Bitmap(r.Width,r.Height);
        try {using(var g=Graphics.FromImage(b)) g.CopyFromScreen(r.Location,Point.Empty,r.Size);}
        catch {b.Dispose();throw;}
        return b;
    }
}
sealed class Selector : Form {
    Point start;
    bool drag;
    public Rectangle Selection;
    public Selector() {
        FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
        Bounds=SystemInformation.VirtualScreen; TopMost=true; ShowInTaskbar=false;
        DoubleBuffered=true; Cursor=Cursors.Cross; KeyPreview=true;
        BackgroundImage=Program.Grab(Bounds); BackgroundImageLayout=ImageLayout.None;
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape) DialogResult=DialogResult.Cancel;};
        MouseDown+=(s,e)=>{if(e.Button!=MouseButtons.Left){DialogResult=DialogResult.Cancel;return;}
            start=e.Location;drag=true;};
        MouseMove+=(s,e)=>{if(drag){Selection=Box(start,e.Location);Invalidate();}};
        MouseUp+=(s,e)=>{if(!drag)return; drag=false;Selection=Box(start,e.Location);
            if(Selection.Width>=100 && Selection.Height>=100) {
                Selection.Offset(Left,Top);DialogResult=DialogResult.OK;
            } else Invalidate();};
    }
    static Rectangle Box(Point a,Point b) {
        return Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        using(var dark=new SolidBrush(Color.FromArgb(114,5,19,34))) {
            g.ExcludeClip(Selection);g.FillRectangle(dark,ClientRectangle);g.ResetClip();
        }
        using(var pen=new Pen(Color.Turquoise,3)) g.DrawRectangle(pen,Selection);
        var p=Screen.FromPoint(Cursor.Position).WorkingArea;p.Offset(-Left,-Top);
        var bar=new Rectangle(p.Left+(p.Width-640)/2,p.Top+18,640,46);
        using(var f=new Font("Microsoft YaHei UI",11,FontStyle.Bold)) {
            g.FillRectangle(Brushes.MidnightBlue,bar);
            TextRenderer.DrawText(g,drag ? Selection.Width+" × "+Selection.Height+"     松开后向下滚动     Enter 完成     Esc 取消" :
                "框选滚动正文，避开固定栏     至少 100 × 100     Esc 取消",f,bar,Color.White,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        }
    }
    protected override void Dispose(bool disposing) {
        if(disposing && BackgroundImage!=null) BackgroundImage.Dispose();base.Dispose(disposing);
    }
}
sealed class Outline : Form {
    public Outline(Rectangle r) {
        TopMost=true;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
        FormBorderStyle=FormBorderStyle.None;r.Inflate(3,3);Bounds=r;
        var reg=new Region(ClientRectangle);
        reg.Exclude(new Rectangle(3,3,Width-6,Height-6)); Region=reg;
        BackColor=Color.MediumTurquoise;
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    protected override CreateParams CreateParams {get{var p=base.CreateParams;p.ExStyle|=0x08000020;return p;}}
}
public class Studio : Form {
    static readonly Color Ink=Color.FromArgb(17,35,50), Teal=Color.FromArgb(0,113,98), Muted=Color.FromArgb(70,91,105);
    readonly Panel canvas=new Panel();
    readonly PictureBox pic=new PictureBox();
    readonly Label summary,info;
    readonly Button save,copy,zoom;
    readonly Timer timer=new Timer();
    Rectangle area; Outline outline; Stitch rolling; bool detail,dirty,finishing;
    int misses;
    Font F(float px,bool bold=false) {return new Font("Microsoft YaHei UI",px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
    Label L(string t,int x,int y,int w,int h,float size,Color c,bool bold=false) {
        var label=new Label{Text=t,Bounds=new Rectangle(x,y,w,h),Font=F(size,bold),ForeColor=c,TextAlign=ContentAlignment.MiddleLeft,BackColor=Color.Transparent};
        Controls.Add(label);return label;
    }
    Button B(string t,int x,int y,int w,int h,EventHandler act,bool primary=false) {
        var b=new Button{Text=t,Bounds=new Rectangle(x,y,w,h),Font=F(15,true),FlatStyle=FlatStyle.Flat,
            BackColor=primary?Teal:Color.White,ForeColor=primary?Color.White:Ink,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=primary?0:1;b.FlatAppearance.BorderColor=Color.FromArgb(199,211,215);
        b.Click+=act;Controls.Add(b);return b;
    }
    public Studio() {
        Text="ScrollWeave   /   长截图";AutoScaleMode=AutoScaleMode.None;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize=new Size(900,590);MinimumSize=Size; StartPosition=FormStartPosition.CenterScreen;
        BackColor=Color.White;DoubleBuffered=true; KeyPreview=true;
        L("ScrollWeave",76,20,210,36,26,Ink,true);
        L("长截图    /    WINDOWS",77,55,215,22,12,Muted,true);
        L("把几屏内容，",30,108,270,40,29,Ink,true);
        L("留在一张图里。",30,148,272,43,29,Teal,true);
        B("框选滚动区域    F2",30,220,240,52,(s,e)=>Start(),true);
        B("导入多张截图",30,284,240,46,(s,e)=>Import());
        L("01    只框正文，避开固定栏",30,358,264,28,15,Ink,true);
        L("02    慢慢下滚，每次保留半屏",30,396,265,28,15,Ink,true);
        L("03    按 Enter 完成，Esc 取消",30,434,266,28,15,Ink,true);
        L("绿框表示已接上，橙框请往回滚一点。",30,476,266,45,14,Muted);
        L("仅在本机处理    ·    MIT 开源",30,539,270,28,14,Teal,true).Anchor=AnchorStyles.Left|AnchorStyles.Bottom;
        summary=L("长图预览",326,20,395,40,18,Ink,true);
        zoom=B("原始尺寸",750,21,122,36,(s,e)=>{detail=!detail;Fit();});zoom.Anchor=AnchorStyles.Top|AnchorStyles.Right;
        canvas.SetBounds(326,72,546,413); canvas.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        canvas.BackColor=Color.FromArgb(236,242,243);canvas.AutoScroll=true;Controls.Add(canvas);
        canvas.Controls.Add(pic);pic.Visible=false;pic.SizeMode=PictureBoxSizeMode.Zoom;
        canvas.Paint+=Empty;
        info=L("准备就绪",326,491,550,33,14,Muted);info.Anchor=AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        save=B("保存 PNG    Ctrl+S",655,530,217,43,(s,e)=>Save(),true);
        copy=B("复制到剪贴板",485,530,158,43,(s,e)=>Copy());
        save.Anchor=copy.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
        zoom.Enabled=copy.Enabled=save.Enabled=false;
        timer.Interval=145;timer.Tick+=Tick;
        Resize+=(s,e)=>Fit();
        KeyDown+=(s,e)=>{if(e.KeyCode==Keys.F2){e.Handled=true;Start();}
            if(e.Control && e.KeyCode==Keys.S)Save();};
        FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing && !Replace())e.Cancel=true;};
        FormClosed+=(s,e)=>{timer.Dispose();if(pic.Image!=null)pic.Image.Dispose();if(rolling!=null)rolling.Dispose();if(outline!=null)outline.Dispose();};
    }
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        using(var brush=new SolidBrush(Teal)) {
            e.Graphics.FillRectangle(brush,30,29,34,38);
            e.Graphics.FillRectangle(Brushes.White,37,37,20,3);
            e.Graphics.FillRectangle(Brushes.White,37,46,14,3);
            e.Graphics.FillRectangle(Brushes.White,37,55,20,3);
        }
        e.Graphics.DrawLine(Pens.Gainsboro,299,18,299,Height-60);
    }
    void Empty(object s,PaintEventArgs e) {
        if(pic.Image!=null)return;
        var g=e.Graphics;int x=canvas.Width/2,y=canvas.Height/2;
        using(var pen=new Pen(Teal,2))using(var font=F(16,true)){
            g.FillRectangle(Brushes.White,x-62,y-114,124,184);
            g.DrawRectangle(pen,x-62,y-114,124,184);
            for(int i=0;i<8;i++)g.DrawLine(pen,x-42,y-90+i*18,x+(i%3==2?5:40),y-90+i*18);
            pen.DashStyle=DashStyle.Dash;g.DrawLine(pen,x-85,y-8,x+85,y-8);
            TextRenderer.DrawText(g,"完成后在这里检查接缝",font,new Rectangle(0,y+94,canvas.Width,35),Muted,TextFormatFlags.HorizontalCenter);
        }
    }
    bool Replace(){return !dirty || MessageBox.Show(this,"当前长图还未保存，确定放弃它吗？","ScrollWeave",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;}
    void Fit() {
        if(pic.Image==null)return;
        canvas.AutoScrollPosition=Point.Empty;
        pic.Bounds=detail?new Rectangle(Point.Empty,pic.Image.Size):new Rectangle(8,8,canvas.Width-16,canvas.Height-16);
        zoom.Text=detail?"适应窗口":"原始尺寸";
    }
    public void ShowResult(Stitch st,string msg) {
        var next=st.Render();var old=pic.Image;pic.Image=next;if(old!=null)old.Dispose();
        pic.Visible=true;detail=false;dirty=true;Fit();
        copy.Enabled=save.Enabled=zoom.Enabled=true;
        summary.Text=st.Width+" × "+st.Height+" px    /    "+st.Count+" 帧";
        info.Text=msg;
    }
    void Trouble(Exception ex) {MessageBox.Show(this,ex.Message,"ScrollWeave",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    void Start() {
        if(!Visible || !Replace())return;
        Hide();
        try {
            System.Threading.Thread.Sleep(220);
            using(var choose=new Selector()){
                if(choose.ShowDialog()!=DialogResult.OK){Show();return;} area=choose.Selection;
            }
            if(!Program.RegisterHotKey(Handle,1,0,13) || !Program.RegisterHotKey(Handle,2,0,27))
                throw new InvalidOperationException("Enter 或 Esc 正被占用，请关闭冲突工具后重试。");
            rolling=new Stitch();System.Threading.Thread.Sleep(160);
            using(var first=Program.Grab(area))rolling.Add(first);
            outline=new Outline(area);outline.Show();
            misses=0;finishing=false;timer.Interval=220;timer.Start();
        }catch(Exception ex){Finish(false);Trouble(ex);}
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x312 && rolling!=null && !finishing) {
            if(m.WParam.ToInt32()==1) {Tick(null,EventArgs.Empty);if(rolling!=null)Finish(true);}
            else Finish(false);
            return;
        }
        base.WndProc(ref m);
    }
    void Tick(object sender,EventArgs args) {
        if(finishing)return;
        timer.Interval=145;
        try {
            using(var b=Program.Grab(area)) {
                int n=rolling.Add(b);
                if(n<0) misses++; else misses=0;
                outline.BackColor=misses>0 ? Color.DarkOrange:Teal;
            }
        }catch(Exception ex){Finish(rolling.Count>0); Trouble(ex);}
    }
    void Finish(bool accept) {
        timer.Stop();finishing=true;
        Program.UnregisterHotKey(Handle,1);Program.UnregisterHotKey(Handle,2);
        if(outline!=null){outline.Dispose();outline=null;}
        Show();Activate();
        try{if(accept && rolling!=null && rolling.Count>0)ShowResult(rolling,misses>0?"末帧未匹配，已保留到最后一次绿框。请检查结尾。":"已生成长图，可切到原始尺寸检查接缝。");}
        catch(Exception ex){Trouble(ex);}
        finally{if(rolling!=null)rolling.Dispose();rolling=null;}
    }
    public static Stitch ReadFiles(string[] names) {
        var st=new Stitch();
        try {
            foreach(string name in names.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase)){
                using(var b=new Bitmap(name))if(st.Add(b)<0)throw new ArgumentException(Path.GetFileName(name)+" 无法可靠匹配，请检查文件名顺序并保留半屏重叠。");
            }
            return st;
        } catch {st.Dispose();throw;}
    }
    void Import() {
        if(!Replace())return;
        using(var dlg=new OpenFileDialog{Multiselect=true,Title="按文件名升序拼接，例如 01、02、03",Filter="截图|*.png;*.bmp;*.jpg;*.jpeg"}) {
            if(dlg.ShowDialog(this)!=DialogResult.OK)return;
            try{using(var st=ReadFiles(dlg.FileNames))ShowResult(st,"按文件名升序拼接，已跳过重复画面。");}catch(Exception ex){Trouble(ex);}
        }
    }
    void Save() {
        if(pic.Image==null)return;
        using(var d=new SaveFileDialog{Filter="PNG 图片|*.png",FileName="ScrollWeave-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png"}){
            if(d.ShowDialog(this)!=DialogResult.OK)return;
            try{pic.Image.Save(d.FileName,ImageFormat.Png);dirty=false;info.Text="已保存   "+Path.GetFileName(d.FileName);}
            catch(Exception ex){Trouble(ex);}
        }
    }
    void Copy(){if(pic.Image==null)return;try{Clipboard.SetImage(pic.Image);info.Text="已复制到剪贴板。";}catch(Exception ex){Trouble(ex);}}
}
}
