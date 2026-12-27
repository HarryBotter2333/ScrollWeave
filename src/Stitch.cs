using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ScrollWeave {
public sealed class Stitch : IDisposable {
    // Retain only the new rows and a small signature of the last accepted screen.
    readonly List<Bitmap> pieces = new List<Bitmap>();
    int[] last;
    const int Columns = 80;
    public int Width, Height, ViewHeight;
    public int Count { get { return pieces.Count; } }

    static int[] Sample(Bitmap b) {
        var pixels = new int[b.Height * Columns];
        var row = new int[b.Width];
        var data = b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try {
            for (int y=0;y<b.Height;y++) {
                Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                for (int x=0;x<Columns;x++) pixels[y*Columns+x]=row[(2*x+1)*b.Width/(2*Columns)];
            }
        } finally { b.UnlockBits(data); }
        return pixels;
    }

    // Compare up to ~150 sampled scanlines per displacement, then check every row.
    static double Error(int[] a,int[] b,int shift,int h,bool full,double cutoff) {
        int len=h-shift, step=full ? 1 : Math.Max(1,len/150);
        int size=((len+step-1)/step)*Columns, bad=0;
        int stop=(int)(cutoff*size)+1;
        for(int y=0;y<len;y+=step) {
            int p=y*Columns, q=p+shift*Columns;
            for(int x=0;x<Columns;x++) {
                int u=a[q+x],v=b[p+x];
                if(u==v) continue;
                if(Math.Abs((u&255)-(v&255))+Math.Abs(((u>>8)&255)-((v>>8)&255))+Math.Abs(((u>>16)&255)-((v>>16)&255))>27) bad++;
            }
            if (bad>stop) return 1;
        }
        return (double)bad/size;
    }
    static int Match(int[] a,int[] b,int h) {
        if(Error(a,b,0,h,true,0.001)<0.0006) return 0;
        int best=-1; double first=1,second=1;
        for(int d=1;d<=h*3/4;d++) {
            double loss=Error(a,b,d,h,false,0.024);
            if(loss<first) {second=first;first=loss;best=d;}
            else if(loss<second) second=loss;
        }
        if(best<1 || first>0.013 || second-first<0.0012) return -1;
        double actual=Error(a,b,best,h,true,0.014);
        if(actual>0.013 || actual+0.0006>=Error(a,b,0,h,true,0.016)) return -1;
        return best;
    }

    // 0 duplicate, -1 uncertain, positive values are newly accepted rows.
    public int Add(Bitmap frame) {
        if(frame.Width<100 || frame.Height<100 || frame.Width>10000 || frame.Height>20000)
            throw new ArgumentException("截图宽高至少 100 像素，最大 10000 × 20000。");
        if(last!=null && (frame.Width!=Width || frame.Height!=ViewHeight))
            throw new ArgumentException("请使用尺寸一致的截图。");
        int[] next=Sample(frame);
        int add=last==null ? frame.Height : Match(last,next,frame.Height);
        if(add<=0) return add;
        if(Height+add>60000 || (long)(Height+add)*frame.Width>50000000)
            throw new InvalidOperationException("已达到长度或内存上限，请先保存这一段。");
        pieces.Add(frame.Clone(new Rectangle(0,frame.Height-add,frame.Width,add),PixelFormat.Format32bppArgb));
        last=next; Width=frame.Width; ViewHeight=frame.Height; Height+=add;
        return add;
    }
    public Bitmap Render() {
        if(Count==0) throw new InvalidOperationException("没有图片。");
        var image=new Bitmap(Width,Height,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(image)) {
            g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
            int y=0;
            foreach(var b in pieces){g.DrawImageUnscaled(b,0,y);y+=b.Height;}
        }
        return image;
    }
    public void Dispose() {
        foreach(var b in pieces)b.Dispose();
        pieces.Clear(); last=null; Height=Width=ViewHeight=0;
    }
}
}
