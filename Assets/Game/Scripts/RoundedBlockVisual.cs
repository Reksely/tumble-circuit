using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit
{
    // Cache is scoped to a scene root. Each generated mesh has exactly one existing
    // OwnedPresentationMesh owner, even when many blocks share its dimensions.
    sealed class RoundedBlockMeshCache:MonoBehaviour
    {
        public readonly Dictionary<Vector3,Mesh> Fits=new Dictionary<Vector3,Mesh>();
        public Mesh Source;
        public void Own(Mesh mesh) {var holder=new GameObject("Owned rounded block mesh");holder.transform.SetParent(transform,false);holder.AddComponent<OwnedPresentationMesh>().Value=mesh;}
    }
    internal static class RoundedBlockVisual
    {
        public static void Build(Transform owner,Vector3 size,Color color,Vector3 offset=default)
        {
            var prefab=Resources.Load<GameObject>("SoftBlock");
            if(!prefab){WorldArt.Shape("Block visual",PrimitiveType.Cube,offset,size,color,owner,false);return;}
            var cache=owner.root.GetComponent<RoundedBlockMeshCache>();if(!cache)cache=owner.root.gameObject.AddComponent<RoundedBlockMeshCache>();
            if(!cache.Source) {
                // Bake the Blender import's axis conversion before fitting. The
                // source is still the authored bevel mesh, not replacement geometry.
                var model=Object.Instantiate(prefab);model.transform.position=Vector3.zero;
                try {
                    var pieces=new List<CombineInstance>();
                    foreach(var filter in model.GetComponentsInChildren<MeshFilter>()) {
                        if(!filter.sharedMesh||!filter.sharedMesh.isReadable)continue;
                        for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)pieces.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=sub,transform=filter.transform.localToWorldMatrix});
                    }
                    if(pieces.Count>0) {
                        cache.Source=new Mesh{name="Authored rounded block source",indexFormat=IndexFormat.UInt32};cache.Source.CombineMeshes(pieces.ToArray(),true,true);cache.Source.RecalculateBounds();cache.Own(cache.Source);
                    }
                }finally{model.SetActive(false);Object.Destroy(model);}
            }
            if(!cache.Source){WorldArt.Shape("Block visual",PrimitiveType.Cube,offset,size,color,owner,false);return;}
            if(!cache.Fits.TryGetValue(size,out var mesh)) {
                mesh=Fit(cache.Source,size);cache.Fits[size]=mesh;cache.Own(mesh);
            }
            var frame=new GameObject("Fitted rounded block");frame.transform.SetParent(owner,false);frame.transform.localPosition=offset;
            frame.AddComponent<MeshFilter>().sharedMesh=mesh;frame.AddComponent<MeshRenderer>().sharedMaterial=WorldArt.Material(color);
        }
        static Mesh Fit(Mesh source,Vector3 size)
        {
            var mesh=Object.Instantiate(source);mesh.name="Rounded block "+size;
            var bounds=source.bounds;var half=bounds.extents;var vertices=mesh.vertices;var normals=mesh.normals;
            // The bevel strip keeps its own scale while only the flat middle spans
            // stretch. Horizontal corners remain soft even on a thin landing lip.
            float radius=Mathf.Min(half.x,half.y,half.z)*.36f;
            // Flat-face normals identify the authored bevel's inner boundary.
            // Use it when present instead of assuming every Blender export has the
            // same bevel width.
            for(int axis=0;axis<3;axis++) {
                float inner=0;
                for(int i=0;i<vertices.Length&&i<normals.Length;i++)if(Mathf.Abs(normals[i][axis])<.005f)
                    inner=Mathf.Max(inner,Mathf.Abs(vertices[i][axis]-bounds.center[axis]));
                float authored=half[axis]-inner;
                if(inner>0&&authored>.001f)radius=Mathf.Min(radius,authored);
            }
            float horizontalRadius=Mathf.Min(.28f,Mathf.Min(size.x,size.z)*.45f);
            var fittedRadii=new Vector3(horizontalRadius,Mathf.Min(.14f,size.y*.45f),horizontalRadius);
            for(int i=0;i<vertices.Length;i++) {
                Vector3 v=vertices[i]-bounds.center,derivative=Vector3.one;
                for(int axis=0;axis<3;axis++) {
                    float a=Mathf.Abs(v[axis]),inner=half[axis]-radius,newHalf=size[axis]*.5f,fittedRadius=fittedRadii[axis];
                    if(a>=inner) {derivative[axis]=fittedRadius/radius;v[axis]=Mathf.Sign(v[axis])*(newHalf-fittedRadius+(a-inner)*derivative[axis]);}
                    else {derivative[axis]=(newHalf-fittedRadius)/Mathf.Max(.0001f,inner);v[axis]*=derivative[axis];}
                }
                vertices[i]=v;
                if(i<normals.Length)normals[i]=new Vector3(normals[i].x/Mathf.Max(.0001f,derivative.x),normals[i].y/Mathf.Max(.0001f,derivative.y),normals[i].z/Mathf.Max(.0001f,derivative.z)).normalized;
            }
            mesh.vertices=vertices;mesh.normals=normals;mesh.RecalculateBounds();mesh.RecalculateTangents();return mesh;
        }
    }
}
