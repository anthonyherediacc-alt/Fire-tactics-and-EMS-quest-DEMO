using System.Collections.Generic;
using UnityEngine;

namespace EMS.Training
{
    // Cosmetic deformation of the thin oxygen reservoir. It does not drive chest movement.
    public sealed class EMSOxygenReservoir : MonoBehaviour
    {
        EMSPhysicalTool item;
        Transform fold;
        Collider contact;
        float squeeze;
        public void Initialize(EMSPhysicalTool tool)
        {
            item=tool;var bag=transform.Find("Reservoir bag");if(!bag)return;
            contact=bag.GetComponent<Collider>();
            if(!contact)return;
            fold=new GameObject("Flexible reservoir").transform;fold.SetParent(transform,false);
            var mesh=bag.GetComponent<MeshFilter>();fold.position=bag.TransformPoint(mesh.sharedMesh.bounds.center);
            var parts=new List<Transform>();foreach(Transform part in transform)
                if(part==bag||part.name.StartsWith("Reservoir welded seam"))parts.Add(part);
            foreach(var part in parts)part.SetParent(fold,true);
        }
        public void Tick(bool active,EMSControllerHands[] hands,float dt)
        {
            if(!fold)return;float input=0;
            if(active&&(item.Held||item.Attached))foreach(var hand in hands){
                if(!hand||!hand.CanOperate||(contact.ClosestPoint(hand.Palm)-hand.Palm).sqrMagnitude>.034f*.034f)continue;
                if(hand.Holds(item))input=Mathf.Max(input,hand.Forefinger);
                else if(hand.Empty)input=Mathf.Max(input,hand.Grasp);
            }
            squeeze=active?Mathf.MoveTowards(squeeze,input,dt*5):0;
            fold.localScale=new Vector3(1-.27f*squeeze,1-.63f*squeeze,1);
        }
    }
}
