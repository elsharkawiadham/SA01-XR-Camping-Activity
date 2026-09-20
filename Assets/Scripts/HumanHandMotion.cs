using System.Linq;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class HumanHandMotion : MonoBehaviour
{
    public ControllerHandVisual pose;
    public Transform model,forearm,upperArm;
    public CampfireWoodQuest quest;
    Transform[] joints;
    Quaternion[] rest;
    float curl;
    void Start() {
        joints=model.GetComponentsInChildren<Transform>().Where(t=>t.name.Contains("Proximal") || t.name.Contains("Intermediate") || t.name.Contains("Distal")).ToArray();
        rest=joints.Select(t=>t.localRotation).ToArray();
    }
    void LateUpdate()
    {
        bool holding=pose.left ? quest.wood.Any(w=>w.parent==quest.stack) : quest.HasTool;
        curl=Mathf.MoveTowards(curl,Mathf.Max(CampsiteXRInput.Grip(pose.left),holding?.7f:0),Time.deltaTime*6);
        for(int i=0;i<joints.Length;i++) joints[i].localRotation=rest[i]*Quaternion.Euler((joints[i].name.Contains("Thumb")?18:45)*curl,0,0);
        var yaw=Quaternion.Euler(0,pose.head.eulerAngles.y,0);
        var shoulder=pose.head.position+yaw*new Vector3(pose.left?-.19f:.19f,-.23f,-.09f);
        var wrist=model.TransformPoint(new Vector3(0,0,-.08f));
        var elbow=Vector3.Lerp(shoulder,wrist,.5f)+yaw*new Vector3(pose.left?-.09f:.09f,-.19f,-.09f);
        Segment(upperArm,shoulder,elbow,.09f); Segment(forearm,elbow,wrist,.065f);
    }
    static void Segment(Transform t,Vector3 a,Vector3 b,float width) {
        t.position=(a+b)*.5f; t.rotation=Quaternion.FromToRotation(Vector3.up,b-a); t.localScale=new Vector3(width,Vector3.Distance(a,b)*.5f,width);
    }
}
