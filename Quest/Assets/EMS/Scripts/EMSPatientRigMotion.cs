using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace EMS.Training
{
    /// <summary>Editable native clips, blended over scenario time. The AR anchor is outside the animation hierarchy.</summary>
    [DisallowMultipleComponent]
    public sealed class EMSPatientRigMotion : MonoBehaviour
    {
        [SerializeField] Transform rigRoot;
        public AnimationClip[] clips = Array.Empty<AnimationClip>();
        public bool MotionPaused = true;
        public float transitionSeconds = 1.25f;
        Transform[] bones = Array.Empty<Transform>();
        Quaternion[] rest = Array.Empty<Quaternion>();
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationClipPlayable[] players;
        readonly float[] weights = {1,0,0};
        EMSPatientPresentation presentation;
        float elapsed;
        EMSPatientReactions reactions;
        EMSPatientGuarding guarding;
        EMSProceduralDistress procedural;
        public bool Procedural => procedural!=null && procedural.Ready;
        public float Recoil => Procedural?procedural.Recoil:0;
        public EMSPatientGuarding Guarding => guarding;
        public EMSPatientReactions Reactions => reactions;
        public bool TryReact(EMSDemoReaction kind) => !MotionPaused && IsConfigured && reactions != null && reactions.TryStart(kind);
        public bool IsConfigured => rigRoot && (Procedural || clips != null && clips.Length == 3 && clips.All(c=>c));
        public int AnimatedJointCount => bones.Length;
        public float ElapsedSeconds => elapsed;
        public Transform RigRoot => rigRoot;
        void Awake() { presentation=GetComponent<EMSPatientPresentation>(); Initialize(rigRoot); }
        public void Initialize(Transform root=null) { Bind(root ? root : transform.Find("Patient — animated team model")); }
        public void Bind(Transform root)
        {
            guarding?.Dispose();guarding=null;procedural=null;reactions?.Reset();RestorePose(); DestroyGraph(); rigRoot=root;elapsed=0;
            reactions=new EMSPatientReactions(transform,root);
            if(!root){bones=Array.Empty<Transform>();rest=Array.Empty<Quaternion>();return;}
            bones=root.GetComponentsInChildren<Transform>(true);rest=bones.Select(b=>b.localRotation).ToArray();
            weights[0]=1;weights[1]=weights[2]=0;
            if(Application.isPlaying){
                procedural=new EMSProceduralDistress(transform,root);
                guarding=new EMSPatientGuarding(transform,root);
                if(Procedural)Evaluate(0);else if(IsConfigured)CreateGraph();
            }
        }
        void CreateGraph()
        {
            var animator=rigRoot.GetComponent<Animator>(); if(!animator)animator=rigRoot.gameObject.AddComponent<Animator>();
            animator.enabled=true;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController=null;
            graph=PlayableGraph.Create("EMS patient clip mixer");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer=AnimationMixerPlayable.Create(graph,3);
            players=new AnimationClipPlayable[3];
            for(int i=0;i<3;i++){players[i]=AnimationClipPlayable.Create(graph,clips[i]);players[i].SetApplyFootIK(false);players[i].SetApplyPlayableIK(false);graph.Connect(players[i],0,mixer,i);}
            AnimationPlayableOutput.Create(graph,"Patient",animator).SetSourcePlayable(mixer);
            graph.Play();Evaluate(0);
        }
        void Update(){ Advance(Time.deltaTime,presentation?presentation.State:DemoPatientState.ResponsiveDistressed); }
        public void Advance(float deltaSeconds,DemoPatientState state)
        {
            if(MotionPaused||!IsConfigured||!Finite(deltaSeconds)||deltaSeconds<=0)return;
            int target=(int)state;if(target<0||target>2)return;
            elapsed+=deltaSeconds;
            reactions?.Advance(deltaSeconds);
            float factor=1-Mathf.Exp(-deltaSeconds*4/Mathf.Max(.1f,transitionSeconds));
            for(int i=0;i<3;i++)weights[i]=Mathf.Lerp(weights[i],i==target?1:0,factor);
            Evaluate(elapsed);
        }
        public void Sample(float seconds,DemoPatientState state)
        {
            if(!IsConfigured||!Finite(seconds)||(int)state<0||(int)state>2)return;
            for(int i=0;i<3;i++)weights[i]=i==(int)state?1:0;
            if(Application.isPlaying)Evaluate(Mathf.Max(0,seconds));
            else clips[(int)state].SampleAnimation(rigRoot.gameObject,Mathf.Repeat(seconds,clips[(int)state].length));
        }
        void Evaluate(float seconds)
        {
            guarding?.Remove();reactions?.RemoveOverlay();
            float expression=weights[0]+weights[1]*.09f+weights[2]*.30f;
            if(Procedural)procedural.Apply(seconds,expression,reactions.Intensity,guarding?.Episode?.Support>.05f);
            else{
                if(!graph.IsValid())return;
                for(int i=0;i<3;i++){players[i].SetTime(Mathf.Repeat(seconds,clips[i].length));players[i].SetSpeed(0);mixer.SetInputWeight(i,weights[i]);}
                graph.Evaluate(0);
            }
            reactions?.Apply(expression);
            guarding?.Apply(seconds,expression,reactions?.Intensity??0);
        }
        public void RestorePose(){ for(int i=0;i<bones.Length;i++)if(bones[i])bones[i].localRotation=rest[i]; }
        public void ResetPlayback(){guarding?.Reset();procedural?.Reset();reactions?.Reset();elapsed=0;weights[0]=1;weights[1]=weights[2]=0;RestorePose();Evaluate(0);}
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        void DestroyGraph(){ if(graph.IsValid())graph.Destroy(); }
        void OnDestroy(){guarding?.Dispose();DestroyGraph();}
        void OnDisable(){guarding?.Remove();reactions?.Reset();RestorePose();}
    }
}

