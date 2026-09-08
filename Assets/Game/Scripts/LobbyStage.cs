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
            Quad("Soft character shadow",parent,new Vector3(2.3f,.015f,0),new Vector3(4.8f,3.4f,1),Quaternion.Euler(90,0,0),shadow);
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
