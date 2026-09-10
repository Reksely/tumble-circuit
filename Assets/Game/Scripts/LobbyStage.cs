using UnityEngine;

namespace TumbleCircuit
{
    public static class LobbyStage
    {
        static Material backdrop,shadow;
        public static void Build(Transform parent)
        {
            if(!backdrop)backdrop=new Material(Resources.Load<Shader>("Lobby/LobbyBackdrop"));
            if(!shadow)shadow=new Material(Resources.Load<Shader>("Lobby/LobbyShadow"));
            Quad("Lobby backdrop",parent,new Vector3(2.3f,3,4),new Vector3(40,25,1),Quaternion.identity,backdrop);
            var podium=new GameObject("Character display platform").transform;podium.SetParent(parent,false);
            podium.localPosition=new Vector3(2.3f,-.26f,0);
            RoundedBlockVisual.Build(podium,new Vector3(3.8f,.42f,2.35f),GameCatalog.Hex("D887AD"));
            RoundedBlockVisual.Build(podium,new Vector3(3.9f,.16f,2.42f),GameCatalog.Hex("FFF0DD"),Vector3.up*.18f);
            Quad("Soft character shadow",parent,new Vector3(2.3f,.011f,0),new Vector3(2.9f,1.6f,1),Quaternion.Euler(90,0,0),shadow);
        }
        // Fit every skin's visible feet to the same presentation ground, without
        // changing its gameplay root or any collider/animation pivot.
        public static void Ground(Transform model)
        {
            if(!model||!model.parent)return;
            var root=model.parent;var position=root.localPosition;position.y=0;root.localPosition=position;
            float bottom=float.PositiveInfinity;
            foreach(var renderer in model.GetComponentsInChildren<Renderer>())
                if(renderer.enabled)bottom=Mathf.Min(bottom,renderer.bounds.min.y);
            if(!float.IsInfinity(bottom)){position.y=.04f-bottom;root.localPosition=position;}
        }
        static void Quad(string name,Transform parent,Vector3 position,Vector3 scale,Quaternion rotation,Material material)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Quad);obj.name=name;obj.transform.SetParent(parent,false);
            obj.transform.localPosition=position;obj.transform.localScale=scale;obj.transform.localRotation=rotation;
            var collider=obj.GetComponent<Collider>();collider.enabled=false;Object.Destroy(collider);
            var renderer=obj.GetComponent<Renderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
    }
}
