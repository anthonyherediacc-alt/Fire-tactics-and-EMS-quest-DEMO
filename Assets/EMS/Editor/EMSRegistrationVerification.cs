using System;
using UnityEngine;
using EMS.Training;
public static class EMSRegistrationVerification
{
 static void Check(bool c,string s){if(!c)throw new Exception(s);}
 public static string Run(){
  Vector3[] model={new Vector3(-.2f,0,.4f),new Vector3(.2f,0,.4f),new Vector3(-.14f,0,-.2f),new Vector3(.14f,0,-.2f),new Vector3(0,.2f,0)};
  var rotation=Quaternion.Euler(7,127,-4);var position=new Vector3(1.7f,.8f,-2.5f);var real=new Vector3[model.Length];
  for(int i=0;i<model.Length;i++)real[i]=position+rotation*(model[i]*1.06f);
  Check(EMSLandmarkFit.Solve(model,real,true,out var pose,out var scale,out var rms,out var max,out var error),error);
  Check(Vector3.Distance(pose.position,position)<.0001f&&Quaternion.Angle(pose.rotation,rotation)<.05f&&Mathf.Abs(scale-1.06f)<.0001f&&max<.0001f,"Rigid fit/scale recovery incorrect");
  for(int i=0;i<model.Length;i++)real[i]=position+rotation*model[i];
  Check(EMSLandmarkFit.Solve(model,real,false,out pose,out scale,out rms,out max,out error)&&max<.0001f&&scale==1,"Fixed-scale fit failed");
  var planar=new[]{model[0],model[1],model[2],model[3]};var target=new[]{real[0],real[1],real[2],real[3]};
  Check(EMSLandmarkFit.Solve(planar,target,false,out pose,out scale,out rms,out max,out error)&&max<.0001f,"Noncollinear planar fit failed");
  Vector3[] line={Vector3.zero,Vector3.right,Vector3.right*2};Check(!EMSLandmarkFit.Solve(line,line,false,out pose,out scale,out rms,out max,out error),"Collinear points accepted");
  var invalid=(Vector3[])model.Clone();invalid[0]=new Vector3(float.NaN,0,0);Check(!EMSLandmarkFit.Solve(invalid,real,false,out pose,out scale,out rms,out max,out error),"NaN point accepted");
  for(int i=0;i<model.Length;i++)real[i]=new Vector3(-model[i].x,model[i].y,model[i].z);
  Check(EMSLandmarkFit.Solve(model,real,false,out pose,out scale,out rms,out max,out error)&&max>.03f,"Mirrored noncoplanar data falsely reported an exact fit");
  Check(Vector3.Dot(Vector3.Cross(pose.rotation*Vector3.right,pose.rotation*Vector3.up),pose.rotation*Vector3.forward)>.999f,"Reflected transform produced");
  return "Registration: rigid transform, measured scale, fixed scale, planar landmarks, collinear rejection, non-finite rejection, mirrored residual and proper rotation passed.";
 }
}
