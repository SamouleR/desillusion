using System.Collections.Generic;
using UnityEngine;

public static class CompactValley
{
    static float Ground(float x,float z)
    {
        if (Physics.Raycast(new Vector3(x,2.4f,z),Vector3.down,out var hit,12f,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return hit.point.y;
        return 0f;
    }

    public static void Build(Transform valley, Transform root, Material rock)
    {
        foreach (var sun in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            if(sun.type==LightType.Directional)
            {
                sun.color=new Color(.53f,.69f,1);
                sun.intensity=.54f;
            }
        BoundsWall(root,new Vector3(-14.8f,3,-22),new Vector3(1,24,66));
        BoundsWall(root,new Vector3(14.8f,3,-22),new Vector3(1,24,66));
        BoundsWall(root,new Vector3(0,3,-54),new Vector3(31,24,1));
        BoundsWall(root,new Vector3(0,3,10),new Vector3(31,24,1));
        var trees=new List<(Transform trunk,Transform crown)>();
        foreach (var renderer in valley.GetComponentsInChildren<MeshRenderer>())
        {
            var trunk=renderer.transform;
            if(!trunk.name.StartsWith("Jeune pin") || !trunk.name.Contains("écorce")) continue;
            var crown=trunk.parent.Find(trunk.name.Replace("écorce","houppier"));
            if(crown) trees.Add((trunk,crown));
        }
        for(int i=0;trees.Count>0 && i<58;i++)
        {
            int side=i%2==0?1:-1;
            float z=-52+i/2*1.14f+Mathf.Sin(i*2.7f)*.65f;
            float x=side*(7.2f+5.4f*Mathf.PerlinNoise(i*.82f,1.3f));
            var tree=trees[i%trees.Count];
            var bounds=tree.trunk.GetComponent<MeshRenderer>().bounds;
            var anchor=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            var pair=new GameObject("Pin de lisière").transform;
            pair.position=anchor;
            foreach(var part in new[]{tree.trunk,tree.crown})
            {
                var copy=Object.Instantiate(part,part.parent);
                copy.SetParent(pair,true);
            }
            pair.SetParent(root,true);
            pair.position=new Vector3(x,Ground(x,z)-.06f,z);
            pair.rotation=Quaternion.Euler(0,i*137.5f,0);
            pair.localScale*=.77f+.32f*Mathf.PerlinNoise(i*.3f,3);
        }
        foreach(var entry in new[]{("Bûches de la grotte",.85f),("Tronc fossilisé",1.3f),
            ("Torche préhistorique",.75f),("Foyer importé",1.1f),("Fagot sec",.52f),
            ("Pointe de silex",.32f),("Pyrite",.36f)})
        {
            var prop=GameObject.Find(entry.Item1);
            if(!prop) continue;
            var parts=prop.GetComponentsInChildren<MeshRenderer>();
            if(parts.Length==0 || prop.GetComponent<MeshRenderer>()) continue;
            Bounds box=parts[0].bounds;
            foreach(var part in parts) box.Encapsulate(part.bounds);
            float span=Mathf.Max(box.size.x,box.size.y,box.size.z);
            if(span<entry.Item2*1.6f) continue;
            var wrapper=new GameObject("Modèle à échelle du joueur").transform;
            wrapper.position=new Vector3(box.center.x,box.min.y,box.center.z);
            var children=new List<Transform>();
            foreach(Transform child in prop.transform) children.Add(child);
            foreach(var child in children) child.SetParent(wrapper,true);
            wrapper.localScale=Vector3.one*(entry.Item2/span);
            wrapper.position=prop.transform.position;
            wrapper.SetParent(prop.transform,true);
        }
        var wood=new Material(rock){color=new Color(.25f,.14f,.075f)};
        var hide=new Material(rock){color=new Color(.72f,.41f,.21f)};
        var origin=new Vector3(-5.4f,Ground(-5.4f,-31),-31);
        var posts=new List<Vector3>();
        for(int i=0;i<6;i++)
        {
            float a=(35+i*57)*Mathf.Deg2Rad;
            var foot=origin+new Vector3(Mathf.Cos(a)*1.7f,0,Mathf.Sin(a)*1.25f);
            var head=origin+new Vector3(.28f+.14f*Mathf.Cos(a),2.28f,.13f*Mathf.Sin(a));
            Pole(root,foot,head+Vector3.up*.29f,wood);
            posts.Add(foot);
            if(i==0) continue;
            var panel=new Mesh{name="Peau tendue"};
            panel.vertices=new[]{posts[i-1]+Vector3.up*.13f,foot+Vector3.up*.1f,head};
            panel.uv=new[]{Vector2.zero,Vector2.right,new Vector2(.53f,1)};
            panel.triangles=new[]{0,1,2};panel.RecalculateNormals();
            var skin=new GameObject("Pan de l'abri").transform;
            skin.SetParent(root,false);
            skin.gameObject.AddComponent<MeshFilter>().sharedMesh=panel;
            skin.gameObject.AddComponent<MeshRenderer>().sharedMaterial=hide;
        }
        var fire=origin+new Vector3(1.95f,.15f,.25f);
        var lamp=new GameObject("Braises du bivouac").AddComponent<Light>();
        lamp.transform.SetParent(root,true);
        lamp.transform.position=fire+Vector3.up*.48f;
        lamp.range=9; lamp.intensity=4; lamp.color=new Color(1,.31f,.065f);
        var glow=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        glow.color=new Color(1f,.30f,.045f);
        for(int i=0;i<6;i++)
        {
            var coal=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            coal.name="Charbon incandescent";coal.transform.SetParent(root,true);
            coal.transform.position=fire+new Vector3(.20f*Mathf.Cos(i),.065f,.15f*Mathf.Sin(i));
            coal.transform.localScale=new Vector3(.155f,.068f,.13f);
            coal.GetComponent<Collider>().enabled=false;coal.GetComponent<Renderer>().sharedMaterial=glow;
        }
        for(int i=0;i<4;i++)
        {
            var dir=Quaternion.Euler(0,i*43,0)*Vector3.right*.39f;
            Pole(root,fire-dir,fire+dir,wood);
        }
        var sparks=new GameObject("Étincelles portées par le vent").AddComponent<ParticleSystem>();
        sparks.transform.SetParent(root,true);
        sparks.transform.position=fire;
        sparks.transform.rotation=Quaternion.Euler(-80,15,0);
        var main=sparks.main; main.startSize=new ParticleSystem.MinMaxCurve(.012f,.056f);
        main.startSpeed=.68f; main.startLifetime=1.5f;main.startColor=new Color(1,.46f,.1f);
        var emission=sparks.emission; emission.rateOverTime=26;
        var shape=sparks.shape;shape.radius=.18f;shape.angle=13;
        var shader=Shader.Find("Sprites/Default");
        if(shader) sparks.GetComponent<ParticleSystemRenderer>().material=new Material(shader);
        Ridge(root,rock);
    }

    static void Pole(Transform root,Vector3 start,Vector3 end,Material bark)
    {
        var pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        pole.name="Bois du bivouac";pole.transform.SetParent(root,true);
        pole.transform.position=(start+end)*.5f;
        pole.transform.up=(end-start).normalized;
        pole.transform.localScale=new Vector3(.09f,(end-start).magnitude*.5f,.09f);
        pole.GetComponent<Renderer>().sharedMaterial=bark;
        pole.GetComponent<Collider>().enabled=false;
    }

    static void BoundsWall(Transform root,Vector3 center,Vector3 size)
    {
        var wall=new GameObject("Limite de la vallée").AddComponent<BoxCollider>();
        wall.transform.SetParent(root,true);
        wall.transform.position=center; wall.size=size;
    }

    static void Ridge(Transform root,Material rock)
    {
        var vertices=new List<Vector3>();var uv=new List<Vector2>();var indices=new List<int>();
        for(int i=0;i<=36;i++)
        {
            float t=i/36f,z=-46+24*t,x=2.2f+3.1f*Mathf.Sin(t*Mathf.PI);
            float bed=Ground(x,z);
            for(int j=0;j<4;j++)
            {
                float dx=j==0?-1.35f:j==1?-.77f:j==2?.77f:1.35f;
                float height=j==0||j==3?-.05f:1.08f*Mathf.Pow(Mathf.Sin(t*Mathf.PI),2);
                vertices.Add(new Vector3(x+dx,bed+height,z));uv.Add(new Vector2(dx*.55f,z*.55f));
                if(i==0||j==0) continue;
                int k=vertices.Count-1;
                indices.AddRange(new[]{k-5,k-1,k,k-5,k,k-4});
            }
        }
        var mesh=new Mesh{name="Sentier surélevé de la rive"};mesh.SetVertices(vertices);mesh.SetUVs(0,uv);
        mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
        var ridge=new GameObject(mesh.name);ridge.transform.SetParent(root,false);
        ridge.AddComponent<MeshFilter>().sharedMesh=mesh;ridge.AddComponent<MeshRenderer>().sharedMaterial=rock;
        ridge.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
}
