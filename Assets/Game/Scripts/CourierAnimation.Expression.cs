using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit
{
    public sealed partial class CourierAnimation
    {
        sealed class Face
        {
            public Transform Smile,Open;
            public Renderer SmileRenderer,Tongue;
            public Quaternion SmileRest;
            public Vector3 OpenScale;
        }
        sealed class Ear
        {
            public Transform Pivot;
            public Quaternion Rest;
            public float Side,Angle;
        }
        Face face;
        Ear[] ears;

        // Imported meshes use Blender axes. These pivots use the runner's axes so facial
        // deformation is consistent in the lobby, on a turning runner, and on replicas.
        void InitializeExpression(Transform[] parts,Transform frame)
        {
            var smile=parts.FirstOrDefault(t=>t.name=="Smile")?.GetComponent<Renderer>();
            if(smile) {
                var center=BoundsInFrame(smile,frame).center;
                var pivot=Pivot("Smile expression pivot",smile.transform.parent,frame,frame.TransformPoint(center));
                smile.transform.SetParent(pivot,true);
                face=new Face{Smile=pivot,SmileRenderer=smile,SmileRest=pivot.localRotation};
                var prefab=Resources.Load<GameObject>("CourierExpression");
                if(prefab) {
                    var opening=Pivot("Open mouth expression pivot",pivot.parent,frame,frame.TransformPoint(center+new Vector3(0,.008f,.016f)));
                    var model=Object.Instantiate(prefab,opening);
                    var cavity=model.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name=="Mouth_Open");
                    if(cavity) {
                        // Fit the new expression to the authored smile rather than its FBX import units.
                        float width=BoundsInFrame(smile,frame).size.x*1.18f;
                        float factor=width/Mathf.Max(.001f,BoundsInFrame(cavity,frame).size.x);
                        model.transform.localScale*=factor;
                        foreach(var renderer in model.GetComponentsInChildren<Renderer>()) {
                            renderer.sharedMaterial=WorldArt.Material(renderer.name=="Mouth_Tongue"?new Color(.96f,.24f,.39f):new Color(.08f,.035f,.065f));
                            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                        }
                        face.Open=opening;face.OpenScale=opening.localScale;
                        face.Tongue=model.GetComponentsInChildren<Renderer>().FirstOrDefault(r=>r.name=="Mouth_Tongue");
                        opening.gameObject.SetActive(false);
                    } else Object.Destroy(opening.gameObject);
                }
            }
            ears=new[]{"Left","Right"}.Select(side=> {
                var outer=parts.FirstOrDefault(t=>t.name=="MallowEar_"+side);
                if(!outer)return null;
                var bounds=BoundsInFrame(outer.GetComponent<Renderer>(),frame);
                var pivot=Pivot("Ear motion pivot "+side,outer.parent,frame,frame.TransformPoint(bounds.center-Vector3.up*bounds.size.y*.4f));
                outer.SetParent(pivot,true);
                var inner=parts.FirstOrDefault(t=>t.name=="MallowInner_"+side);if(inner)inner.SetParent(pivot,true);
                return new Ear{Pivot=pivot,Rest=pivot.localRotation,Side=side=="Left"?-1:1};
            }).Where(ear=>ear!=null).ToArray();
        }
        static Transform Pivot(string name,Transform parent,Transform frame,Vector3 position)
        {
            var pivot=new GameObject(name).transform;pivot.SetPositionAndRotation(position,frame.rotation);pivot.SetParent(parent,true);return pivot;
        }
        static Bounds BoundsInFrame(Renderer renderer,Transform frame)
        {
            var local=renderer.localBounds;var bounds=new Bounds(frame.InverseTransformPoint(renderer.transform.TransformPoint(local.center)),Vector3.zero);
            for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
                bounds.Encapsulate(frame.InverseTransformPoint(renderer.transform.TransformPoint(local.center+Vector3.Scale(local.extents,new Vector3(x,y,z)))));
            return bounds;
        }
        // "phase" is the run cycle's own turn count; only the running ear sway follows it, so the
        // ears stay locked to the authored stride instead of drifting against it. Everything else
        // here is wall-clock and keeps using "time".
        void RenderExpression(CourierPose pose,float time,float phase,float pace,float landing,bool reduced,float smoothing)
        {
            if(face!=null) {
                bool happy=pose==CourierPose.Celebrate||pose==CourierPose.Jump;
                bool surprised=pose==CourierPose.Fall||pose==CourierPose.Stunned;
                bool open=face.Open&&(happy||surprised);
                face.SmileRenderer.enabled=!open;
                // Turn the original small smile down around its own center for an eliminated runner.
                face.Smile.localRotation=face.SmileRest*Quaternion.AngleAxis(pose==CourierPose.Out?180:0,Vector3.forward);
                if(face.Open) {
                    face.Open.gameObject.SetActive(open);
                    float pulse=!reduced&&pose==CourierPose.Celebrate?Mathf.Sin(time*5)*.07f:0;
                    face.Open.localScale=Vector3.Scale(face.OpenScale,surprised?new Vector3(.56f,1.18f,1):new Vector3(1,1+pulse,1));
                    if(face.Tongue)face.Tongue.enabled=happy;
                }
            }
            foreach(var ear in ears) {
                float motion=pose==CourierPose.Run?Mathf.Sin(phase*Mathf.PI*2-1.1f+ear.Side*.3f)*7*pace:
                    pose==CourierPose.Celebrate?Mathf.Sin(time*5-.7f+ear.Side*.2f)*9:
                    pose==CourierPose.Jump?-7:pose==CourierPose.Fall?5:pose==CourierPose.Dive?-11:Mathf.Sin(time*2.1f+ear.Side)*1.8f;
                float target=(motion-Mathf.Clamp01(landing)*9)*ear.Side;
                ear.Angle=reduced?0:Mathf.Lerp(ear.Angle,target,1-Mathf.Exp(-Mathf.Max(0,smoothing)*14));
                ear.Pivot.localRotation=ear.Rest*Quaternion.AngleAxis(ear.Angle,Vector3.forward);
            }
        }
    }
}
