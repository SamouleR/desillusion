using System;
using UnityEngine;

public static class BiomeVallee
{
    const string Folder="BiomeVallee/";
    [Serializable] class Gallery { public Vector3[] vertices; public int[] indices; public int mouthIndices; public Vector3[] floorVertices; public int[] floorIndices; }
    [Serializable] class Instance { public int id; public float x,y,z,yaw,scale; }
    [Serializable] class Swatch { public int id,slot; public string key; }
    [Serializable] class Entries<T> { public T[] items; }

    public static void Install(Transform root,Material entrance,Material chamber)
    {
        var data=JsonUtility.FromJson<Gallery>(Resources.Load<TextAsset>(Folder+"Galerie").text);
        var mesh=new Mesh{name="Galerie sculptée dans Blender",vertices=data.vertices,subMeshCount=2};
        int mouthIndices=data.mouthIndices>0 ? data.mouthIndices : 5*40*6;
        mesh.SetTriangles(data.indices,0,mouthIndices,0);
        mesh.SetTriangles(data.indices,mouthIndices,data.indices.Length-mouthIndices,1);
        mesh.RecalculateNormals();
        root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        root.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{entrance,chamber};
        root.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;

        if(data.floorVertices!=null && data.floorIndices!=null)
        {
            var floor=new GameObject("Sol subdivisé de la galerie");
            floor.transform.SetParent(root,false);
            var ground=new Mesh{name=floor.name,vertices=data.floorVertices,triangles=data.floorIndices};
            ground.RecalculateNormals();
            floor.AddComponent<MeshFilter>().sharedMesh=ground;
            floor.AddComponent<MeshRenderer>().sharedMaterial=chamber;
            floor.AddComponent<MeshCollider>().sharedMesh=ground;
        }

        var placements=JsonUtility.FromJson<Entries<Instance>>(Resources.Load<TextAsset>(Folder+"Placements").text);
        var swatches=JsonUtility.FromJson<Entries<Swatch>>(Resources.Load<TextAsset>(Folder+"Materiaux").text);
        var templates=new GameObject[7];
        var materials=new Material[7][];

        var shader=Shader.Find("Desillusion/Vallee Prehistorique");
        for(int i=0;i<templates.Length;i++)
        {
            templates[i]=Resources.Load<GameObject>(Folder+"Plante"+i);
            var rend=templates[i].GetComponentInChildren<MeshRenderer>();
            var slots=rend.sharedMaterials;

            for(int j=0;j<slots.Length;j++)
            {
                var mat=new Material(shader){enableInstancing=true};
                var swatch=Array.Find(swatches.items,row=>row.id==i && row.slot==j);
                if(swatch!=null) mat.SetTexture("_BaseMap",Resources.Load<Texture2D>(Folder+swatch.key));
                else mat.SetColor("_BaseColor",new Color(.25f,.31f,.12f));
                bool foliage=(i==0 && j==1)||i==1||i==2||i==4||i==6;
                mat.SetFloat("_Cutoff",foliage?.32f:0f);
                mat.SetFloat("_Wind",foliage?.016f:0f);
                slots[j]=mat;
            }
            materials[i]=slots;
        }
        foreach(var item in placements.items)
        {
            var obj=UnityEngine.Object.Instantiate(templates[item.id],new Vector3(item.x,item.y,item.z),
                Quaternion.Euler(0,item.yaw,0));
            var bounds=obj.GetComponentInChildren<MeshRenderer>().bounds;
            obj.transform.localScale*=item.scale/Mathf.Max(.001f,bounds.size.x,bounds.size.y,bounds.size.z);
            obj.transform.SetParent(root,true);
            var rend=obj.GetComponentInChildren<MeshRenderer>();
            rend.sharedMaterials=materials[item.id];
        }
        Debug.Log("[BIOME] "+placements.items.Length+" instances, "+mesh.vertexCount+" sommets de galerie.");
    }
}
