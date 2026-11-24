# Controller-free hands and airway equipment

The two articulated-hand models and tracking prefabs come from the Hand Visualizer sample in Unity XR Hands 1.10.0. Unity Technologies retains copyright. The package license and third-party notices accompany this file. [Unity XR Hands documentation](https://docs.unity3d.com/Packages/com.unity.xr.hands@1.10/manual/index.html)

The bag-valve mask uses original modeled geometry and the project's existing clear facial shell and soft seal. The self-inflating bulb, inlet, ribs, valve and trajectories were authored for this simulation. Ambu SPUR II was used as a reference for the form and the squeeze/refill behavior. Manufacturer artwork is not embedded. [Ambu product reference](https://www.ambu.com/emergency-care-and-training/resuscitators/product/ambu-spur-ii)


## Patient motion and active bleeding

The default fracture patient uses an original Unity procedural solver. The two-bone reach constraints were informed by Guillaume Blanc’s MIT-licensed ozz-animation work. Daniel Holden’s spring reference informed the fast attack and slower recovery of the protective motion. The simulation uses locally authored code. [ozz-animation IK](https://github.com/guillaumeblanc/ozz-animation/blob/master/include/ozz/animation/runtime/ik_two_bone_job.h) · [Spring-It-On](https://theorangeduck.com/page/spring-roll-call)

The pulse-driven stream and floor deposits are original simulation visuals. Continuous flow and spurting were referenced as observable case cues. [American Red Cross](https://www.redcross.org/take-a-class/resources/learn-first-aid/bleeding-life-threatening-external)

The kneeling partner uses the supplied team model. Its source and texture credits are in Assets/EMS/Models/TeamPatient/ASSET-SOURCES.md.
