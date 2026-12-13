using UnityEngine;

// A flame stays upright even when its carrier rotates. Growth starts on ignition.
public sealed class SanctuaryFire : MonoBehaviour
{
    public float height = .064f;
    public float width = .048f;
    public Light glow;
    public float brightness;
    public Renderer wood, candle;
    private MaterialPropertyBlock properties;
    public Material charred;
    private Material fresh;
    private float birth, seed;
    private Vector3 previous, drift;
    private void OnEnable()
    {
        birth = Time.time;
        seed = (GetInstanceID() % 167) * .17f;
        previous = transform.position;
        drift = Vector3.zero;
        if(wood && fresh == null) fresh = wood.sharedMaterial;
        Animate();
    }
    private void OnDisable()
    {
        if(wood && fresh) wood.sharedMaterial = fresh;
    }
    private void LateUpdate() => Animate();
    private void Animate()
    {
        float age = Time.time - birth;
        float heat = Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.38f));
        float t = Time.time + seed;
        float flutter = .88f + .18f*Mathf.PerlinNoise(t*8,seed)+.057f*Mathf.Sin(21*t);
        Vector3 velocity = (transform.position-previous)/Mathf.Max(.001f,Time.deltaTime);
        previous = transform.position;
        drift = Vector3.Lerp(drift,Vector3.ClampMagnitude(-velocity*.39f,.49f),1-Mathf.Exp(-11*Time.deltaTime));
        transform.rotation = Quaternion.FromToRotation(Vector3.up,(Vector3.up+Vector3.ProjectOnPlane(drift,Vector3.up)).normalized);
        transform.localScale = new Vector3(width*(.25f+.75f*heat),height*flutter*(.1f+.9f*heat),width);
        if(candle){
            properties ??= new MaterialPropertyBlock();
            properties.SetFloat("_Heat",heat*flutter);
            candle.SetPropertyBlock(properties);
        }
        if(glow) glow.intensity = brightness*flutter*heat;
        if(wood && age>.23f && wood.sharedMaterial!=charred)wood.sharedMaterial=charred;
    }
}

