using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class ValleyCameraReview
{
    const string Flag="Temp/ValleyCameraReview";
    static double ready, nextStatus;
    static ValleyCameraReview() { EditorApplication.update+=Tick; }

    [MenuItem("Préhistoire/Vérifier les vues du parcours")]
    public static void Begin() { File.WriteAllText(Flag,"requested"); }

    static void Tick()
    {
        if(!File.Exists(Flag) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.timeSinceStartup>nextStatus)
        {
            nextStatus=EditorApplication.timeSinceStartup+15;
            Debug.Log("[REVUE] "+scene.name+" jeu="+EditorApplication.isPlaying+" modifiée="+scene.isDirty+" cam="+Camera.main+" porche="+GameObject.Find("Porche et galerie calcaire"));
        }
        if(scene.name!="Salle1_Prehistoire") return;
        if(!EditorApplication.isPlaying)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty) return;
            SessionState.SetBool(Flag,true);
            EditorApplication.isPlaying=true;
            return;
        }
        if(!GameObject.Find("Porche et galerie calcaire")) return;
        if(ready==0) ready=EditorApplication.timeSinceStartup+2;
        if(EditorApplication.timeSinceStartup<ready) return;
        File.Delete(Flag);
        try
        {
            Capture("Bivouac",new Vector3(.3f,1.58f,-38),new Vector3(-4,1,-29));
            Capture("Porche",new Vector3(.45f,1.55f,-25),new Vector3(0,1.5f,-17));
            Capture("Chambre",new Vector3(-.6f,1.58f,-4),new Vector3(.9f,1.35f,3.8f));
            var bounds=GameObject.Find("Limite de la vallée");
            Debug.Log("[VALLEE COMPACTE] limites="+(bounds!=null)+" musique="+
                (Resources.Load<AudioClip>("MusiqueVallee/Grotte")!=null)+" pins="+
                (GameObject.Find("Pin de lisière")!=null));
        }
        finally
        {
            ready=0;
            if(SessionState.GetBool(Flag,false)) EditorApplication.isPlaying=false;
            SessionState.EraseBool(Flag);
        }
    }

    static void Capture(string name,Vector3 position,Vector3 look)
    {
        string folder="Tools/Previews/ValleeNocturne";
        Directory.CreateDirectory(folder);
        var go=new GameObject("Vérification du point de vue");
        var cam=go.AddComponent<Camera>();if(Camera.main) cam.CopyFrom(Camera.main);cam.enabled=false;
        go.transform.position=position;go.transform.LookAt(look);cam.aspect=16f/9;cam.fieldOfView=66;
                var intersect=typeof(HandleUtility).GetMethod("IntersectRayMesh",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
        if(intersect!=null) foreach(float u in new[]{.22f,.5f,.78f})
        {
            var ray=cam.ViewportPointToRay(new Vector3(u,.52f));
            float best=100;string first="";
            foreach(var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if(!mf.sharedMesh || !mf.TryGetComponent<Renderer>(out var rend) || !rend.enabled || !rend.bounds.IntersectRay(ray,out float near) || near>best) continue;
                object[] args={ray,mf.sharedMesh,mf.transform.localToWorldMatrix,new RaycastHit()};
                if((bool)intersect.Invoke(null,args) && ((RaycastHit)args[3]).distance<best)
                {best=((RaycastHit)args[3]).distance;first=AnimationUtility.CalculateTransformPath(mf.transform,null);}
            }
            Debug.Log("[VISIBILITE] "+name+" "+u+" "+best+" "+first);
        }
        var target=RenderTexture.GetTemporary(960,540,24);
        var previous=RenderTexture.active;
        var image=new Texture2D(960,540,TextureFormat.RGB24,false);
        try
        {
            var request=new UniversalRenderPipeline.SingleCameraRequest{destination=target};
            RenderPipeline.SubmitRenderRequest(cam,request);
            RenderTexture.active=target;image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active=previous;RenderTexture.ReleaseTemporary(target);
            Object.Destroy(image);Object.Destroy(go);
        }
    }
}
