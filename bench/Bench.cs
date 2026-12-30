using Godot; using System; using System.Diagnostics;
public partial class Bench : SceneTree {
  static double H(long s,long x,long y,long z){ long n=((s^x^y^z)*0x27d4eb2d)&0xffffffff; n=(n*n)&0xffffffff; n^=n>>15; return (double)(n&0xffff)/32767.5-1.0; }
  static double F(double t)=>t*t*(3.0-2.0*t);
  static double L(double a,double b,double t)=>a+(b-a)*t;
  static double Ruido(long s,double x,double y,double z){
    long x0=(long)Math.Floor(x),y0=(long)Math.Floor(y),z0=(long)Math.Floor(z);
    double u=F(x-x0),v=F(y-y0),w=F(z-z0);
    long a=x0*501125321,b=y0*1136930381,c=z0*1720413743,a1=a+501125321,b1=b+1136930381,c1=c+1720413743;
    double p=L(L(H(s,a,b,c),H(s,a1,b,c),u),L(H(s,a,b1,c),H(s,a1,b1,c),u),v);
    double q=L(L(H(s,a,b,c1),H(s,a1,b,c1),u),L(H(s,a,b1,c1),H(s,a1,b1,c1),u),v);
    return L(p,q,w); }
  static double Corre(long n){ double t=0; for(long i=0;i<n;i++) t+=Ruido(42,i*0.137,i*0.071,i*0.053); return t; }
  public override void _Initialize(){
    var gd=GD.Load<GDScript>("res://bench/ruido.gd"); const int n=1000000; Corre(n); 
    for(int k=0;k<3;k++){ var s=Stopwatch.StartNew(); var r=Corre(n); var c=s.Elapsed.TotalMilliseconds;
      s.Restart(); var g=(double)gd.Call("corre",n); var d=s.Elapsed.TotalMilliseconds;
      GD.Print($"C# {c:F1} ms ({r:F6})  GDScript {d:F1} ms ({g:F6})  x{d/c:F0}"); }
    Quit(); } }
