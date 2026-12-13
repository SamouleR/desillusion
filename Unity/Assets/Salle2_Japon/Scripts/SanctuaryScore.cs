using UnityEngine;

public sealed class SanctuaryScore : MonoBehaviour
{
    public enum Theme { Garden, Omen, Paper, Dawn }
    private static readonly string[] Tracks = { "Jardin", "Presages", "Papier", "Aube" };
    private readonly AudioSource[] voices = new AudioSource[4];
    private readonly float[] fade = new float[4];
    private float elapsed, reveal = -1, duck, volume;
    private const float FadeSeconds = 2.4f;
    public Theme Current {get; private set;}

    private void Awake()
    {
        for(int i=0;i<voices.Length;i++)
        {
            var o=new GameObject("Musique · "+Tracks[i]);
            o.transform.SetParent(transform,false);
            var v=voices[i]=o.AddComponent<AudioSource>();
            v.playOnAwake=false;
            v.loop=true;
            v.spatialBlend=0;
            v.volume=0;
            v.priority=100;
            v.clip=Resources.Load<AudioClip>("Partition/"+Tracks[i]);
        }
        Begin(Theme.Garden,.32f);
    }

    private float target;
    private void Begin(Theme theme,float level)
    {
        target=level;
        Current=theme;
        int n=(int)theme;
        if(fade[n]<=0 && voices[n].clip) voices[n].Play();
    }

    public void Bell() => duck=2.3f;
    public void Discovery() => Begin(Theme.Paper,.32f);
    public void Alignment() => Begin(Theme.Omen,.29f);
    public void Centered(bool centered) => target=centered?.11f:.29f;
    public void Totality(){reveal=elapsed;target=.035f;}

    private void Update()
    {
        float dt=Time.deltaTime;
        elapsed+=dt;
        if(Current==Theme.Garden && elapsed>=5.6f) Begin(Theme.Omen,.39f);
        if(reveal>=0 && elapsed-reveal>=2.5f)
        {
            reveal=-1;
            Begin(Theme.Dawn,.43f);
        }
        duck=Mathf.Max(0,duck-dt);
        volume=Mathf.MoveTowards(volume,target*(1-.64f*Mathf.SmoothStep(0,1,duck)),dt*(duck>1?2.4f:.34f));
        for(int i=0;i<voices.Length;i++)
        {
            bool active=i==(int)Current;
            if(!active && fade[i]<=0)continue;
            fade[i]=Mathf.MoveTowards(fade[i],active?1:0,dt/FadeSeconds);
            voices[i].volume=volume*Mathf.Sin(fade[i]*Mathf.PI*.5f);
            if(!active && fade[i]<=0)voices[i].Stop();
        }
    }
}
