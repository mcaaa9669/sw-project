using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
public static class TimerRimAsset {
 public static void Build(string originalPath,string generatedPath,string outputPath) {
  using(var orig=new Bitmap(originalPath)) using(var gen=new Bitmap(generatedPath)) using(var aligned=new Bitmap(orig.Width,orig.Height,PixelFormat.Format32bppArgb)) {
   // Align the model output using the unchanged metal highlights across the middle of the bar.
   int x=gen.Width*3/4,top=-1,bottom=-1;
   for(int y=0;y<gen.Height;y++){var c=gen.GetPixel(x,y);if(c.A>180&&c.R>100&&c.G>140&&c.B>150){if(top<0)top=y;bottom=y;}}
   int ox=orig.Width*3/4,ot=-1,ob=-1;
   for(int y=0;y<orig.Height;y++){var c=orig.GetPixel(ox,y);if(c.A>180&&c.R>100&&c.G>140&&c.B>150){if(ot<0)ot=y;ob=y;}}
   if(top<0||ot<0||bottom<=top||ob<=ot)throw new Exception("Frame alignment failed");
   float sy=(float)(bottom-top)/(ob-ot), offset=top-ot*sy;
   using(var g=Graphics.FromImage(aligned)){g.DrawImage(gen,new RectangleF(0,0,orig.Width,orig.Height),new RectangleF(0,offset,gen.Width,orig.Height*sy),GraphicsUnit.Pixel);}
   using(var result=new Bitmap(orig)) {
    int changed=0;
    for(int y=0;y<orig.Height;y++)for(int xx=0;xx<orig.Width;xx++){
     // Only the housing's exterior dark outline; never the interior or flame.
     bool housing=y>=95&&y<=420&&(xx<95||xx>1580||y<140||y>370);
     if(xx>=80&&xx<=395)housing=false;
     if(!housing)continue;
     var o=orig.GetPixel(xx,y);var n=aligned.GetPixel(xx,y);
     bool dark=o.R<28&&o.G<48&&o.B<65;
     if(dark&&n.A>30&&n.G>85&&n.B>85){result.SetPixel(xx,y,n);changed++;}
    }
    result.Save(outputPath,ImageFormat.Png);
    Console.WriteLine("Outer rim pixels changed: "+changed+"; interior/flame preserved; alignment "+sy+", "+offset);
   }
  }
 }
 public static void Preview(string framePath,string fillPath,string outputPath) {
  using(var b=new Bitmap(1120,180,PixelFormat.Format32bppArgb)) using(var g=Graphics.FromImage(b)) using(var f=new Bitmap(framePath)) using(var fill=new Bitmap(fillPath)) {
   g.Clear(Color.FromArgb(31,49,49));g.ScaleTransform(2,2);g.InterpolationMode=InterpolationMode.NearestNeighbor;g.PixelOffsetMode=PixelOffsetMode.Half;
   float left=70,right=22.4f; int sl=400,sr=128;
   float[] sx={0,sl,f.Width-sr,f.Width},dx={0,left,560-right,560};
   for(int i=0;i<3;i++)g.DrawImage(f,new RectangleF(dx[i],9.8f,dx[i+1]-dx[i],60),new RectangleF(sx[i],0,sx[i+1]-sx[i],f.Height),GraphicsUnit.Pixel);
   g.DrawImage(fill,new RectangleF(70,36,466,18),new RectangleF(0,0,fill.Width,fill.Height),GraphicsUnit.Pixel);
   b.Save(outputPath,ImageFormat.Png);
  }
 }
}
