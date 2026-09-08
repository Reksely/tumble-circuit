using UnityEngine;

namespace TumbleCircuit
{
    // A short, silent puff makes departure visible without keeping an inactive body on the court.
    public sealed class RunnerDepartureEffect : MonoBehaviour
    {
        readonly Transform[] puffs=new Transform[6];
        float age;
        public static void Show(Vector3 feet,Transform world)
        {
            if(Application.isBatchMode)return;
            var effect=new GameObject("Departure puff").AddComponent<RunnerDepartureEffect>();
            effect.transform.SetParent(world,true);effect.transform.position=feet+Vector3.up*.8f;
            for(int i=0;i<effect.puffs.Length;i++)
            {
                var puff=WorldArt.Shape("Puff",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.12f,
                    i%2==0?GameCatalog.Cream:GameCatalog.Mint,effect.transform,false);
                puff.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                effect.puffs[i]=puff.transform;
            }
        }
        void Update()
        {
            age+=Time.deltaTime;float t=Mathf.Clamp01(age/.42f);
            for(int i=0;i<puffs.Length;i++)
            {
                float angle=i*Mathf.PI/3;
                puffs[i].localPosition=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle)*.6f,Mathf.Sin(angle))*(.1f+t*.7f)+Vector3.up*t*.3f;
                puffs[i].localScale=Vector3.one*(.12f+Mathf.Sin(t*Mathf.PI)*.28f)*(1-t);
            }
            if(t>=1)Destroy(gameObject);
        }
    }
}
