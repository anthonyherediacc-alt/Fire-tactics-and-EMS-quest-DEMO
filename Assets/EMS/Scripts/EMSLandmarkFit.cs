using System;
using UnityEngine;
namespace EMS.Training
{
 // Proper-rotation least-squares fit (Horn quaternion eigensystem). No world-coordinate persistence.
 public static class EMSLandmarkFit
 {
  public static bool Solve(Vector3[] source,Vector3[] target,bool measureScale,out Pose pose,out float scale,out float rms,out float maximum,out string error)
  {
   pose=Pose.identity;scale=1;rms=maximum=0;error="";
   if(source==null||target==null||source.Length!=target.Length||source.Length<3){error="At least three matched 3D points required";return false;}
   int n=source.Length;Vector3 cs=Vector3.zero,ct=Vector3.zero;
   for(int i=0;i<n;i++){if(!Finite(source[i])||!Finite(target[i])){error="Non-finite landmark";return false;}cs+=source[i];ct+=target[i];}cs/=n;ct/=n;
   if(Degenerate(source)||Degenerate(target)){error="Landmarks overlap or lie on one line";return false;}
   double[,] m=new double[3,3];float denom=0;
   for(int i=0;i<n;i++){var a=source[i]-cs;var b=target[i]-ct;denom+=a.sqrMagnitude;for(int r=0;r<3;r++)for(int c=0;c<3;c++)m[r,c]+=a[r]*b[c];}
   double xx=m[0,0],xy=m[0,1],xz=m[0,2],yx=m[1,0],yy=m[1,1],yz=m[1,2],zx=m[2,0],zy=m[2,1],zz=m[2,2];
   double[,] a4={{xx+yy+zz,yz-zy,zx-xz,xy-yx},{yz-zy,xx-yy-zz,xy+yx,zx+xz},{zx-xz,xy+yx,-xx+yy-zz,yz+zy},{xy-yx,zx+xz,yz+zy,-xx-yy+zz}};
   double[,] v=new double[4,4];for(int i=0;i<4;i++)v[i,i]=1;
   for(int iter=0;iter<80;iter++){
    int p=0,q=1;double largest=0;for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)if(Math.Abs(a4[i,j])>largest){largest=Math.Abs(a4[i,j]);p=i;q=j;}
    if(largest<1e-12)break;double theta=.5*Math.Atan2(2*a4[p,q],a4[q,q]-a4[p,p]),c=Math.Cos(theta),s=Math.Sin(theta);
    for(int k=0;k<4;k++){double x=a4[k,p],y=a4[k,q];a4[k,p]=c*x-s*y;a4[k,q]=s*x+c*y;}
    for(int k=0;k<4;k++){double x=a4[p,k],y=a4[q,k];a4[p,k]=c*x-s*y;a4[q,k]=s*x+c*y;}
    for(int k=0;k<4;k++){double x=v[k,p],y=v[k,q];v[k,p]=c*x-s*y;v[k,q]=s*x+c*y;}
   }
   int best=0;for(int i=1;i<4;i++)if(a4[i,i]>a4[best,best])best=i;
   var rotation=new Quaternion((float)v[1,best],(float)v[2,best],(float)v[3,best],(float)v[0,best]).normalized;
   if(measureScale){float num=0;for(int i=0;i<n;i++)num+=Vector3.Dot(target[i]-ct,rotation*(source[i]-cs));scale=num/denom;if(scale<=0||float.IsNaN(scale)){error="Invalid or reflected scale";return false;}}
   pose=new Pose(ct-rotation*(cs*scale),rotation);
   for(int i=0;i<n;i++){float d=Vector3.Distance(target[i],pose.position+pose.rotation*(source[i]*scale));rms+=d*d;maximum=Mathf.Max(maximum,d);}rms=Mathf.Sqrt(rms/n);
   return true;
  }
  static bool Finite(Vector3 p)=>!float.IsNaN(p.x)&&!float.IsNaN(p.y)&&!float.IsNaN(p.z)&&!float.IsInfinity(p.x)&&!float.IsInfinity(p.y)&&!float.IsInfinity(p.z);
  static bool Degenerate(Vector3[] p){float area=0;for(int i=1;i<p.Length;i++)for(int j=i+1;j<p.Length;j++)area=Mathf.Max(area,Vector3.Cross(p[i]-p[0],p[j]-p[0]).magnitude);return area<.0001f;}
 }
}
