using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using System.Collections.Generic;

// Drives the visible skinned hand only. The original controller keeps its pose driver,
// interactors, ray, haptics and input bindings.
[DefaultExecutionOrder(180)]
public sealed class SanctuaryHand : MonoBehaviour
{
    private NearFarInteractor source;
    private Transform anchor;
    private readonly List<Transform> joints=new();
    private Quaternion[] idle,wrap,pinch;
    private int side;
    private float grip,precision;
    private Transform cuff;
    private Quaternion wrist;
    private Vector3 local;
    private const float Speed=8f;

    public static void Install(Transform rig)
    {
        foreach(var interactor in rig.GetComponentsInChildren<NearFarInteractor>(true))
        {
            var controller=interactor.transform.parent;
            bool left=controller.name=="Left Controller";
            if(!left && controller.name!="Right Controller")continue;
            var prefab=Resources.Load<GameObject>(left?"SanctuaryLeft":"SanctuaryRight");
            if(!prefab)continue;
            foreach(var r in controller.GetComponentsInChildren<Renderer>(true))
                if(r is MeshRenderer || r is SkinnedMeshRenderer)r.forceRenderingOff=true;
            var hand=Instantiate(prefab,controller,false).AddComponent<SanctuaryHand>();
            hand.source=interactor;hand.anchor=controller;hand.side=left?-1:1;
            hand.Prepare();
        }
    }

    private Quaternion[] Rotations()
    {
        var pose=new Quaternion[joints.Count];
        for(int i=0;i<pose.Length;i++)pose[i]=joints[i].localRotation;
        return pose;
    }
    private void ResetPose()
    {
        for(int i=0;i<idle.Length;i++)joints[i].localRotation=idle[i];
    }
    private void Prepare()
    {
        cuff=transform.Find("Manche");
        string prefix=side>0?"R_":"L_";
        var bones=new Dictionary<string,Transform>();
        foreach(var t in GetComponentsInChildren<Transform>())bones[t.name]=t;
        foreach(string finger in new[]{"Index","Middle","Ring","Little","Thumb"})
        {
            string key=prefix+finger;
            joints.Add(bones[key+(finger=="Thumb"?"Metacarpal":"Proximal")]);
            joints.Add(bones[key+(finger=="Thumb"?"Proximal":"Intermediate")]);
            joints.Add(bones[key+"Distal"]);
        }
        idle=Rotations();
        for(int i=0;i<4;i++)Curl(i,63+i*2,134+i*2,193+i*2);
        Reach(12,new Vector3(-side*.012f,-.062f,.028f));
        wrap=Rotations();
        ResetPose();
        for(int i=1;i<4;i++)Curl(i,36+i*7,81+i*9,123+i*9);
        Reach(0,new Vector3(-side*.029f,-.054f,.033f));
        Reach(12,new Vector3(-side*.046f,-.054f,.033f));
        pinch=Rotations();
        ResetPose();
        wrist=Quaternion.Euler(0,0,-side*57f);
        local=new Vector3(0,.01f,-.002f);
        transform.SetLocalPositionAndRotation(local,wrist);
    }
    void Curl(int finger,float a,float b,float c)
    {
        for(int k=0;k<3;k++){
            var bone=joints[3*finger+k];
            var dir=Quaternion.Euler(k==0?a:k==1?b:c,0,0)*Vector3.forward;
            bone.rotation=Quaternion.FromToRotation(bone.GetChild(0).position-bone.position,transform.TransformDirection(dir))*bone.rotation;
        }
    }
    // Fit the thumb and index to opposite sides of a small object once per hand.
    void Reach(int first,Vector3 tip)
    {
        var end=joints[first+2].GetChild(0);
        Vector3 target=transform.TransformPoint(tip);
        for(int i=0;i<32;i++)
            for(int j=first+2;j>=first;j--){
                var joint=joints[j];
                var delta=Quaternion.FromToRotation(end.position-joint.position,target-joint.position);
                joint.rotation=Quaternion.RotateTowards(Quaternion.identity,delta,7f)*joint.rotation;
            }
    }
    void LateUpdate()
    {
        if(!source || idle==null)return;
        var item=source.hasSelection?source.interactablesSelected[0]:null;
        var grabbed=item as XRGrabInteractable;
        bool mallet=grabbed && grabbed.TryGetComponent<SanctuaryMallet>(out _);
        bool small=grabbed && !mallet;
        bool hold=item!=null || source.isSelectActive;
        float dt=Time.deltaTime;
        grip=Mathf.MoveTowards(grip,hold?1:0,Speed*dt);
        if(hold)precision=small?1:0;
        for(int i=0;i<idle.Length;i++)
            joints[i].localRotation=Quaternion.Slerp(idle[i],precision>0?pinch[i]:wrap[i],Mathf.SmoothStep(0,1,grip));
        Quaternion rotation=Quaternion.Euler(0,0,-side*57f);
        Vector3 position=new Vector3(0,.01f,-.002f);
        if(grabbed && grabbed.attachTransform)
        {
            var point=grabbed.attachTransform;
            var relative=Quaternion.Inverse(anchor.rotation)*point.rotation;
            var center=anchor.InverseTransformPoint(point.position);
            rotation=relative*(mallet ? Quaternion.Euler(22,0,0)*Quaternion.Euler(0,0,-side*90f) : Quaternion.Euler(0,0,-side*56f));
            var held=small?new Vector3(-side*.0375f,-.054f,.033f):new Vector3(0,-.040f,.002f);
            position=Vector3.ClampMagnitude(center,.17f)-rotation*held;
        }
        else if(hold)
        {
            rotation=Quaternion.Euler(0,0,-side*82f);
            position=rotation*new Vector3(0,.045f,-.002f);
        }
        float blend=1-Mathf.Exp(-30f*dt);
        wrist=Quaternion.Slerp(wrist,rotation,blend);
        local=Vector3.Lerp(local,position,blend);
        transform.SetLocalPositionAndRotation(local,wrist);
        // Keep the forearm behind the wrist even when the grip tilts forward.
        cuff.localRotation=Quaternion.Inverse(wrist)*Quaternion.Euler(-22f,-side*24f,-side*62f);
    }
}

