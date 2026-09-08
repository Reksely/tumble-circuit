using UnityEngine;

namespace TumbleCircuit
{
    internal static class RoundedBlockVisual
    {
        public static void Build(Transform owner,Vector3 size,Color color,Vector3 offset=default)
        {
            var prefab=Resources.Load<GameObject>("SoftBlock");
            if(!prefab){WorldArt.Shape("Block visual",PrimitiveType.Cube,offset,size,color,owner,false);return;}
            // FBX root rotation swaps local axes. Fit an identity wrapper instead of
            // scaling those imported axes as though they were world X/Y/Z.
            var frame=new GameObject("Fitted rounded block").transform;frame.SetParent(owner,false);frame.localPosition=offset;
            var model=Object.Instantiate(prefab,frame);
            var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;
            foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            model.transform.position+=frame.position-bounds.center;
            frame.localScale=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,size.z/bounds.size.z);
            foreach(var r in renderers)r.sharedMaterial=WorldArt.Material(color);
            foreach(var c in model.GetComponentsInChildren<Collider>())Object.Destroy(c);
        }
    }
}
