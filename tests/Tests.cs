using System;
using System.Drawing;
using System.Drawing.Imaging;
using ScrollWeave;
class Tests {
 static void Assert(bool v) {if(!v)throw new Exception("Stitch regression");}
 static void Main() {
  var rng=new Random(44);
  using(var src=new Bitmap(320,1600))
  using(var st=new Stitch()) {
   using(var g=Graphics.FromImage(src)){
    for(int i=0;i<1600;i++)using(var pen=new Pen(Color.FromArgb(rng.Next(0x1000000)|unchecked((int)0xff000000))))g.DrawLine(pen,0,i,319,i);
   }
   int y=0;
   foreach(int n in new[]{0,19,0,1,187,101,211,148,222,137,174}) {
    y+=n;
    using(var frame=src.Clone(new Rectangle(0,y,320,400),PixelFormat.Format32bppArgb))
      Assert(st.Add(frame)==(y==0?400:n));
   }
   using(var initial=src.Clone(new Rectangle(0,0,320,400),PixelFormat.Format32bppArgb))Assert(st.Add(initial)==-1);
   Assert(st.Height==1600);
   using(var result=st.Render())for(int x=0;x<320;x++)for(y=0;y<1600;y++)Assert(result.GetPixel(x,y)==src.GetPixel(x,y));
   using(var mismatch=new Bitmap(319,400)){try{st.Add(mismatch);Assert(false);}catch(ArgumentException){}}
  }
  Console.WriteLine("PASS offsets, duplicates, reverse, size mismatch, pixel comparison");
 }
}
