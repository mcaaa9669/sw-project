using System; using System.Drawing;using System.Drawing.Imaging;using System.Drawing.Drawing2D;
public static class RuneSpritePrep {
 public static void Run(string src,string dst){using(var im=new Bitmap(src)){
 int x0=im.Width,y0=im.Height,x1=-1,y1=-1;for(int y=0;y<im.Height;y++)for(int x=0;x<im.Width;x++){if(im.GetPixel(x,y).A>32){x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);}}
 if(x1<0)throw new Exception("Empty sprite");
 using(var b=new Bitmap(80,88,PixelFormat.Format32bppArgb))using(var g=Graphics.FromImage(b)){
 g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;float scale=Math.Min(76f/(x1-x0+1),84f/(y1-y0+1));float w=(x1-x0+1)*scale,h=(y1-y0+1)*scale;
 g.DrawImage(im,new RectangleF((80-w)/2,(88-h)/2,w,h),new RectangleF(x0,y0,x1-x0+1,y1-y0+1),GraphicsUnit.Pixel);b.Save(dst,ImageFormat.Png);}
 Console.WriteLine("Rune C sprite prepared: 80x88 RGBA; cropped transparent margins.");
 }}
}
