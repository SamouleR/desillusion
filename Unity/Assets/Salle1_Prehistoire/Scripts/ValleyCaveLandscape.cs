using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class ValleyCaveLandscape
{
    public static void Build(Transform valley)
    {
        Transform root = new GameObject("Porche et galerie calcaire").transform;
        root.SetParent(valley, true);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (!shader) return;
        var stone = new Material(shader);
        stone.mainTexture = Resources.Load<Texture2D>("Porche/Strate");
        stone.SetFloat("_Cull", 0);
        stone.SetFloat("_Smoothness", .14f);
        var wet = new Material(stone);
        wet.mainTexture = Resources.Load<Texture2D>("Porche/RocheHumide");
        wet.SetFloat("_Smoothness", .31f);
        var strata=new Material(Shader.Find("Desillusion/Vallee Prehistorique"));
        strata.SetTexture("_BaseMap",stone.mainTexture);strata.SetFloat("_Mode",3);
        strata.SetColor("_BaseColor",new Color(.83f,.77f,.64f));
        var chamber=new Material(strata);
        chamber.SetColor("_BaseColor",new Color(.64f,.52f,.39f));
        foreach (var r in valley.GetComponentsInChildren<MeshRenderer>())
        {
            string name = r.name;
            if (name.StartsWith("Grotte calcaire scannee") || name.StartsWith("Portail naturel") || name.StartsWith("Galerie creuse") ||
                name.StartsWith("Pied gauche fractur") || name.StartsWith("Pied droit fractur"))
            {
                r.enabled = false;
                var obsolete = r.GetComponent<MeshCollider>();
                if (obsolete) obsolete.enabled = false;
            }
            if (name.StartsWith("Chambre rocheuse") || name.StartsWith("Stalactite roche"))
                r.sharedMaterial = chamber;
            if(name.StartsWith("Sol praticable") || name.StartsWith("Terrasse des peintures"))
                r.sharedMaterial=chamber;
            if(name.StartsWith("Sol forestier"))
            {
                var soil=r.material;
                if(soil.HasProperty("_RockMap"))
                {
                    soil.SetTexture("_RockMap",stone.mainTexture);
                    soil.SetTexture("_TrailMap",soil.GetTexture("_BaseMap"));
                }
            }
        }
        BiomeVallee.Install(root,strata,chamber);
        CompactValley.Build(valley,root,wet);
        var mouth = new GameObject("Lune sur le front de taille").AddComponent<Light>();
        mouth.transform.SetParent(root,true);
        mouth.transform.position=new Vector3(-3.2f,3.8f,-23);
        mouth.type=LightType.Point; mouth.range=10; mouth.intensity=2.2f; mouth.color=new Color(.49f,.65f,.91f);
        var alcove=new GameObject("Lueur réfléchie dans la chambre").AddComponent<Light>();
        alcove.transform.SetParent(root,true);
        alcove.transform.position=new Vector3(2.6f,2.1f,1.8f);
        alcove.range=8; alcove.intensity=1.6f; alcove.color=new Color(1,.57f,.30f);
        var native=GameObject.Find("Vallée des Arches - assets Unity");
        if (!native) return;
        var rex=native.transform.Find("T. rex de la vallee");
        if (rex) InstantiateAt(rex,root,new Vector3(6,0,-40),65);
        var fern=native.transform.Find("Fougère Skog");
        for (int i=0;fern && i<72;i++)
        {
            float z=-52+i*.46f;
            float x=(i%2==0?1:-1)*(2.7f+2.5f*Mathf.PerlinNoise(i*.31f,.8f));
            InstantiateAt(fern,root,new Vector3(x,0,z),i*137);
        }
        var raptor=native.transform.Find("Velociraptor du sous-bois");
        if (raptor) InstantiateAt(raptor,root,new Vector3(-4,0,-43),110);
        var shelf=native.transform.Find("Bloc de lisière Skog");
        if (shelf)
        {
            for(int i=0;i<8;i++)
            {
                var ledge=Object.Instantiate(shelf,root);
                ledge.position=new Vector3(-3.8f+i*.095f,.46f-i*.095f,-35.2f+i*.21f);
                ledge.rotation=Quaternion.Euler(0,39*i,0);
                ledge.localScale=Vector3.Scale(ledge.localScale,new Vector3(1.7f,.63f,1.1f));
            }
        }
        var spring=new GameObject("Source de la berge");
        spring.transform.SetParent(root,true);
        spring.transform.position=new Vector3(-3.55f,.5f,-35);
        spring.transform.rotation=Quaternion.Euler(-68,15,0);
        var spray=spring.AddComponent<ParticleSystem>();
        var main=spray.main; main.startSize=.026f; main.startSpeed=1.6f;
        main.startLifetime=1.15f; main.gravityModifier=.45f; main.startColor=new Color(.49f,.69f,.83f,.7f);
        var em=spray.emission; em.rateOverTime=48;
        var shape=spray.shape; shape.radius=.11f; shape.angle=13;
        var particles=Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if(particles) spray.GetComponent<ParticleSystemRenderer>().material=new Material(particles);
    }

    static void InstantiateAt(Transform source,Transform parent,Vector3 position,float yaw)
    {
        if (Physics.Raycast(position+Vector3.up*2, Vector3.down,out var hit,6))
            position.y=hit.point.y;
        Transform copy=Object.Instantiate(source,position,Quaternion.Euler(0,yaw,0));
        copy.SetParent(parent,true);
    }
}
