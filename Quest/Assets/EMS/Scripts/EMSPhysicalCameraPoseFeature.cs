using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.NativeTypes;

namespace EMS.Training
{
#if UNITY_EDITOR
    [UnityEditor.XR.OpenXR.Features.OpenXRFeature(UiName="EMS capture-time camera pose",
        BuildTargetGroups=new[]{UnityEditor.BuildTargetGroup.Android},Company="EMS prototype",
        Desc="Historical OpenXR VIEW poses for explicitly enabled physical-patient camera tracking.",
        Version="0.1.0",FeatureId="com.emstraining.capture-pose",OpenxrExtensionStrings="XR_KHR_convert_timespec_time")]
#endif
    public sealed class EMSPhysicalCameraPoseFeature:OpenXRFeature
    {
        [StructLayout(LayoutKind.Sequential)] struct Timespec {public long seconds,nanoseconds;}
        [StructLayout(LayoutKind.Sequential)] struct ReferenceSpaceInfo
        {public XrStructureType type;public IntPtr next;public XrReferenceSpaceType referenceType;public XrPosef pose;}
        [StructLayout(LayoutKind.Sequential)] struct SpaceLocation
        {public XrStructureType type;public IntPtr next;public ulong flags;public XrPosef pose;}
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int GetProc(ulong instance,[MarshalAs(UnmanagedType.LPStr)]string name,out IntPtr function);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int CreateSpace(ulong session,ref ReferenceSpaceInfo info,out ulong space);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int DestroySpace(ulong space);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int LocateSpace(ulong space,ulong baseSpace,long time,ref SpaceLocation location);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate int ConvertTime(ulong instance,ref Timespec monotonicTime,out long xrTime);
        [DllImport("libc",EntryPoint="clock_gettime")] static extern int ClockGetTime(int clock, out Timespec value);
        ulong instance,viewSpace;
        bool sessionRunning;
        GetProc getProc;CreateSpace createSpace;DestroySpace destroySpace;LocateSpace locateSpace;ConvertTime convertTime;
        public bool Available=>sessionRunning&&viewSpace!=0&&convertTime!=null&&locateSpace!=null;
        public string Status {get;private set;}="Camera pose not initialized";
        T Resolve<T>(string name)where T:Delegate
        {
            return getProc(instance,name,out var ptr)>=0&&ptr!=IntPtr.Zero?Marshal.GetDelegateForFunctionPointer<T>(ptr):null;
        }
        protected override bool OnInstanceCreate(ulong xrInstance)
        {
            if(!OpenXRRuntime.IsExtensionEnabled("XR_KHR_convert_timespec_time")){Status="Capture-time conversion unavailable";return false;}
            instance=xrInstance;getProc=Marshal.GetDelegateForFunctionPointer<GetProc>(xrGetInstanceProcAddr);
            createSpace=Resolve<CreateSpace>("xrCreateReferenceSpace");destroySpace=Resolve<DestroySpace>("xrDestroySpace");locateSpace=Resolve<LocateSpace>("xrLocateSpace");convertTime=Resolve<ConvertTime>("xrConvertTimespecTimeToTimeKHR");
            return createSpace!=null&&destroySpace!=null&&locateSpace!=null&&convertTime!=null;
        }
        protected override void OnSessionCreate(ulong session)
        {
            var info=new ReferenceSpaceInfo{type=XrStructureType.ReferenceSpaceCreateInfo,referenceType=XrReferenceSpaceType.View,pose=new XrPosef(Pose.identity)};
            if(createSpace(session,ref info,out viewSpace)<0){viewSpace=0;Status="Historical view space unavailable";}
            else Status="Camera pose ready";
        }
        protected override void OnSessionBegin(ulong session){sessionRunning=true;}
        protected override void OnSessionEnd(ulong session){sessionRunning=false;}
        protected override void OnSessionDestroy(ulong session){sessionRunning=false;if(viewSpace!=0)destroySpace?.Invoke(viewSpace);viewSpace=0;}
        protected override void OnInstanceDestroy(ulong xrInstance){instance=0;getProc=null;createSpace=null;destroySpace=null;locateSpace=null;convertTime=null;}
        public static bool TryMonotonicNow(out long nanoseconds)
        {
            nanoseconds=0;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(ClockGetTime(1,out var value)!=0)return false;
            nanoseconds=value.seconds*1000000000L+value.nanoseconds;return true;
#else
            return false;
#endif
        }
        // Only call with an explicitly established CLOCK_MONOTONIC timestamp.
        // Android UNKNOWN/REALTIME timestamps are not implicitly converted here.
        public bool TryLocateMonotonic(long captureNanoseconds,out Pose trackingFromView)
        {
            trackingFromView=Pose.identity;
            if(!Available||captureNanoseconds<=0||GetCurrentAppSpace()==0)return false;
            var time=new Timespec{seconds=captureNanoseconds/1000000000L,nanoseconds=captureNanoseconds%1000000000L};
            if(convertTime(instance,ref time,out var xrTime)<0){Status="Camera timestamp conversion failed";return false;}
            var location=new SpaceLocation{type=XrStructureType.SpaceLocation};
            if(locateSpace(viewSpace,GetCurrentAppSpace(),xrTime,ref location)<0||(location.flags&15)!=15){Status="Capture-time head pose untracked";return false;}
            var p=location.pose.Position;var r=location.pose.Orientation;
            trackingFromView=new Pose(new Vector3(p.X,p.Y,-p.Z),new Quaternion(-r.X,-r.Y,r.Z,r.W));
            Status="Capture-time head pose available";return true;
        }
    }
}
