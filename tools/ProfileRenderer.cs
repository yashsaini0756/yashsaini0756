using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;

public static class ProfileRenderer {
 struct V {
  public double x,y,z;
  public V(double a,double b,double c){x=a;y=b;z=c;}
  public static V operator -(V a,V b){return new V(a.x-b.x,a.y-b.y,a.z-b.z);}
  public static V cross(V a,V b){return new V(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);}
 }
 class Face {public V[] p; public Color color; public double depth;}
 static List<Face> faces;
 static V rot(V p,double a,double b,double c){
  double x=p.x*Math.Cos(c)-p.y*Math.Sin(c), y=p.x*Math.Sin(c)+p.y*Math.Cos(c), z=p.z;
  double yy=y*Math.Cos(a)-z*Math.Sin(a), zz=y*Math.Sin(a)+z*Math.Cos(a);
  return new V(x*Math.Cos(b)+zz*Math.Sin(b),yy,-x*Math.Sin(b)+zz*Math.Cos(b));
 }
 static void face(V[] p, int red,int green,int blue) {
  V n=V.cross(p[1]-p[0],p[2]-p[0]);
  double l=Math.Sqrt(n.x*n.x+n.y*n.y+n.z*n.z); if(l<.0001)return;
  double light=Math.Abs((-.35*n.x-.55*n.y+.76*n.z)/l);
  double k=.25+.68*light+.32*Math.Pow(light,14);
  Func<int,int> ch=v=>Math.Min(255,Math.Max(0,(int)(v*k)));
  double d=0;foreach(V v in p)d+=v.z;
  faces.Add(new Face{p=p,color=Color.FromArgb(ch(red),ch(green),ch(blue)),depth=d/p.Length});
 }
 static V point(double r,double a,double z,double rx,double ry,double rz){
  return rot(new V(r*Math.Cos(a),r*Math.Sin(a),z),rx,ry,rz);
 }
 static void ring(double radius,double inner,double thick,int teeth,double rx,double ry,double rz,int cr,int cg,int cb){
  int n=teeth*4;
  for(int i=0;i<n;i++){
   double a=2*Math.PI*i/n,b=2*Math.PI*(i+1)/n;
   double r1=radius*((i%4==1||i%4==2)?1:.94);
   int j=(i+1)%n;double r2=radius*((j%4==1||j%4==2)?1:.94);
   V o1=point(r1,a,thick/2,rx,ry,rz),o2=point(r2,b,thick/2,rx,ry,rz);
   V t1=point(r1,a,-thick/2,rx,ry,rz),t2=point(r2,b,-thick/2,rx,ry,rz);
   V i1=point(inner,a,thick/2,rx,ry,rz),i2=point(inner,b,thick/2,rx,ry,rz);
   V q1=point(inner,a,-thick/2,rx,ry,rz),q2=point(inner,b,-thick/2,rx,ry,rz);
   face(new V[]{o1,o2,i2,i1},cr,cg,cb);
   face(new V[]{t1,t2,o2,o1},cr,cg,cb);
   face(new V[]{i1,i2,q2,q1},cr,cg,cb);
   face(new V[]{t2,t1,q1,q2},cr,cg,cb);
  }
 }
 static PointF project(V p){double f=520/(520-p.z);return new PointF((float)(689+p.x*f),(float)(148+p.y*f));}
 static void label(Graphics g,string s,float x,float y,float size,Color c,FontStyle style,string font){
  using(var f=new Font(font,size,style,GraphicsUnit.Pixel))using(var b=new SolidBrush(c))g.DrawString(s,f,b,x,y);
 }
 public static void Render(string dir,int count){
  Directory.CreateDirectory(dir);
  for(int frame=0;frame<count;frame++){
   double t=2*Math.PI*frame/count;
   using(var bmp=new Bitmap(960,320,PixelFormat.Format24bppRgb))
   using(var g=Graphics.FromImage(bmp)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var bg=new LinearGradientBrush(new Rectangle(0,0,960,320),Color.FromArgb(10,15,13),Color.FromArgb(32,44,22),0f))g.FillRectangle(bg,0,0,960,320);
    using(var grid=new Pen(Color.FromArgb(29,134,162,100),1)){
     for(int x=0;x<960;x+=24)g.DrawLine(grid,x,0,x,320);
     for(int y=0;y<320;y+=24)g.DrawLine(grid,0,y,960,y);
    }
    using(var pen=new Pen(Color.FromArgb(85,151,188,91),1)){
     pen.DashStyle=DashStyle.Dot;g.DrawEllipse(pen,537,8,304,304);
     pen.DashStyle=DashStyle.Solid;g.DrawLine(pen,526,148,851,148);g.DrawLine(pen,689,4,689,308);
    }
    faces=new List<Face>();
    double rx=.77+.28*Math.Sin(t),ry=-.27+.32*Math.Cos(t),rz=-.36;
    ring(111,92,12,36,rx,ry,rz+t,141,163,109);
    ring(82,73,8,30,rx+.35*Math.Sin(t+.6),ry+.28*Math.Cos(t),rz-t,109,132,86);
    for(int k=0;k<6;k++){
     double a=k*Math.PI/3+t;
     V[] v=new V[4];
     v[0]=point(24,a-.20,3,rx,ry,rz);v[1]=point(73,a-.07,3,rx,ry,rz);
     v[2]=point(73,a+.07,3,rx,ry,rz);v[3]=point(24,a+.20,3,rx,ry,rz);
     face(v,157,179,123);
    }
    ring(26,7,18,16,rx,ry,rz+t,187,244,53);
    faces.Sort((a,b)=>a.depth.CompareTo(b.depth));
    foreach(var f in faces){
     PointF[] p=new PointF[f.p.Length];for(int j=0;j<p.Length;j++)p[j]=project(f.p[j]);
     using(var b=new SolidBrush(f.color))g.FillPolygon(b,p);
    }
    Color lime=Color.FromArgb(199,246,74),white=Color.FromArgb(238,243,229),muted=Color.FromArgb(161,179,149);
    label(g,"ENGINEERING PORTFOLIO   /   01",37,29,13,lime,FontStyle.Bold,"Consolas");
    label(g,"Yash",31,57,74,white,FontStyle.Bold,"Segoe UI");
    label(g,"Saini.",210,57,74,lime,FontStyle.Bold,"Segoe UI");
    label(g,"Web systems  /  AI agents  /  Android",37,159,22,white,FontStyle.Bold,"Segoe UI");
    label(g,"Developer  •  Jaipur, India",38,199,16,muted,FontStyle.Regular,"Segoe UI");
    using(var pen=new Pen(Color.FromArgb(94,113,72)))g.DrawLine(pen,38,248,435,248);
    using(var b=new SolidBrush(lime))g.FillEllipse(b,39,270,8,8);
    label(g,"OPEN TO PROJECTS",55,262,13,muted,FontStyle.Bold,"Consolas");
    label(g,"MECHANISM  /  3D STUDY",807,290,10,muted,FontStyle.Regular,"Consolas");
    bmp.Save(Path.Combine(dir,frame.ToString("D3",CultureInfo.InvariantCulture)+".bmp"),ImageFormat.Bmp);
   }
  }
 }
 public static void Telemetry(string dir,int count){
  Directory.CreateDirectory(dir);
  string[] lines={"const agent = {","  observe: screen.read,","  plan: model.reason,","  act: system.execute","};"};
  for(int frame=0;frame<count;frame++){
   double t=2*Math.PI*frame/count;
   using(var bmp=new Bitmap(960,190,PixelFormat.Format24bppRgb))
   using(var g=Graphics.FromImage(bmp)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var bg=new LinearGradientBrush(new Rectangle(0,0,960,190),Color.FromArgb(11,16,13),Color.FromArgb(29,40,20),0f))g.FillRectangle(bg,0,0,960,190);
    Color lime=Color.FromArgb(199,246,74),muted=Color.FromArgb(157,177,142);
    using(var pen=new Pen(Color.FromArgb(54,72,46))) {
     for(int x=0;x<960;x+=24)g.DrawLine(pen,x,0,x,190);
     for(int y=0;y<190;y+=24)g.DrawLine(pen,0,y,960,y);
     g.DrawLine(pen,470,12,470,178);
    }
    label(g,"CODE WINDOW  /  AGENT LOOP",24,10,12,lime,FontStyle.Bold,"Consolas");
    int reveal=1+(int)(frame*5/count);
    for(int i=0;i<Math.Min(reveal,5);i++){
     label(g,(i+1).ToString("D2")+"  "+lines[i],24,35+i*26,17,i==reveal-1?lime:muted,FontStyle.Regular,"Consolas");
    }
    label(g,"SIGNAL SIMULATION  /  LIVE",492,10,12,lime,FontStyle.Bold,"Consolas");
    using(var pen=new Pen(Color.FromArgb(90,117,64),1)){
     for(int y=48;y<=150;y+=25)g.DrawLine(pen,494,y,935,y);
    }
    using(var pen=new Pen(lime,2)){
     PointF prev=new PointF(494,100);
     for(int x=1;x<=440;x++){
      double v=100+24*Math.Sin(x*.035+t*2)+12*Math.Sin(x*.071-t*3);
      PointF next=new PointF(494+x,(float)v);g.DrawLine(pen,prev,next);prev=next;
     }
    }
    label(g,"INPUT  /  PLAN  /  ACTION",492,159,12,muted,FontStyle.Regular,"Consolas");
    bmp.Save(Path.Combine(dir,frame.ToString("D3",CultureInfo.InvariantCulture)+".bmp"),ImageFormat.Bmp);
   }
  }
 }
}

