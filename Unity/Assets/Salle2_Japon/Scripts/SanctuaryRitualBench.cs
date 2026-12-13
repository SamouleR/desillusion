using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public sealed class SanctuaryRitualBench : MonoBehaviour
{
    private enum Beat { Waiting, Incense, Candle, Finished }

    [SerializeField] private Transform incenseDrawer, taperDrawer;
    [SerializeField] private Collider incenseHandle, taperHandle, embers, incenseBowl, candleWick;
    [SerializeField] private XRGrabInteractable incense, taper;
    [SerializeField] private Transform incenseBase, incenseTip, taperTip, incenseSeat;
    [SerializeField] private GameObject taperFlame, incenseGlow;
    [SerializeField] private TextMesh guide;

    private Beat beat;
    private Action incenseLit, candleLit;
    private Action<string> announce;
    private bool drawerIncenseOpen, drawerTaperOpen, planted, alight;
    private bool desktopIncense, desktopTaper;
    private Vector3 incenseClosed, taperClosed;
    private sealed class Supply
    {
        public XRGrabInteractable grab;
        public Transform home, tip, foot;
        public SanctuaryDrop physics;
        public GameObject effect;
        public bool dropped;
    }
    private Supply[] sticks, slats;
    private Supply heldStick, heldSlat;
    private float heat;
    private bool hands;
    private SanctuaryDrawer upper,lower;
    private void Present(Supply[] stock, float fraction, bool available)
    {
        foreach(var s in stock)
        {
            if(s.dropped || s.grab.isSelected || s.grab.transform.parent!=s.home)continue;
            bool show=fraction>.02f;
            if(s.grab.gameObject.activeSelf!=show)s.grab.gameObject.SetActive(show);
            bool selectable=available && fraction>.46f;
            if(s.grab.enabled!=selectable)s.grab.enabled=selectable;
        }
    }
    private Supply[] Stock(Transform drawer, bool isStick)
    {
        var grabs=drawer.GetComponentsInChildren<XRGrabInteractable>(true);
        var all=new Supply[grabs.Length];
        for(int i=0;i<all.Length;i++){
            var g=grabs[i]; var tr=g.transform;
            var s=new Supply { grab=g,home=drawer,physics=SanctuaryDrop.Setup(g,isStick?.005f:.014f),
                foot=tr.Find("Pied du bâton"),tip=tr.Find(isStick?"Pointe de l’encens":"Bout de la lamelle") };
            all[i]=s;
            s.effect=s.tip.GetChild(0).gameObject;
            s.effect.SetActive(false);
            g.retainTransformParent=false;
            if(hands)
            {
                var socket=new GameObject("Prise").transform;
                socket.SetParent(tr,false);
                socket.localPosition=Vector3.down*(isStick?.012f:.066f);
                socket.localRotation=Quaternion.Euler(isStick?-12f:-90f,0,0);
                g.useDynamicAttach=false;
                g.attachTransform=socket;
                g.attachEaseInTime=.10f;
                g.throwOnDetach=false;
                g.movementType=XRBaseInteractable.MovementType.Instantaneous;
            }
            g.selectEntered.AddListener(_=>Take(s,isStick));
            g.selectExited.AddListener(_=>Release(s,isStick));
            g.gameObject.SetActive(false);
        }
        return all;
    }

    private void Take(Supply s,bool isStick)
    {
        s.dropped=false;
        if(!hands){
            s.grab.GetComponent<Rigidbody>().isKinematic=true;
            s.grab.GetComponent<Rigidbody>().useGravity=false;
        }
        if(isStick ? planted || beat!=Beat.Incense : beat==Beat.Finished)return;
        if(isStick){
            if(heldStick!=null && heldStick.grab.isSelected && heldStick!=s)return;
            heldStick=s;incense=s.grab;incenseBase=s.foot;incenseTip=s.tip;incenseGlow=s.effect;
        }else{
            if(heldSlat!=null && heldSlat.grab.isSelected && heldSlat!=s)return;
            if(heldSlat!=null && heldSlat!=s){
                heldSlat.effect.SetActive(false);alight=false;heat=0;
                Drop(heldSlat);
            }
            heldSlat=s;taper=s.grab;taperTip=s.tip;taperFlame=s.effect;
        }
    }

    private bool CanPlant(Transform foot)
    {
        Vector3 d=foot.position-incenseSeat.position;
        return d.x*d.x+d.z*d.z<.065f*.065f && Mathf.Abs(d.y)<.085f && incense.transform.up.y>.25f;
    }

    private void Release(Supply s,bool isStick)
    {
        if(!isActiveAndEnabled || !gameObject.scene.isLoaded || s.dropped)return;
        if(isStick && heldStick==s && beat==Beat.Incense && !planted &&
            CanPlant(s.foot)){PlantIncense();return;}
        if(isStick && heldStick==s){heldStick=null;desktopIncense=false;}
        if(!isStick && heldSlat==s){
            heldSlat=null;alight=false;heat=0;desktopTaper=false;
            if(beat!=Beat.Finished)guide.text="Ramasse la lamelle ou prends-en une autre.\nApproche la pointe des braises.";
        }
        Drop(s);
    }

    private void Drop(Supply s)
    {
        s.effect.SetActive(false);
        s.dropped=true;
        if(!hands)s.physics.Fall();
    }

    public void DesktopDrop()
    {
        if(desktopTaper && heldSlat!=null)Release(heldSlat,false);
        if(desktopIncense && heldStick!=null)Release(heldStick,true);
    }

    private static void Slide(Transform drawer,Vector3 closed,bool open,Supply[] all)
    {
        Vector3 target=closed+Vector3.right*(open?.27f:0);
        drawer.localPosition=Vector3.MoveTowards(drawer.localPosition,target,Time.deltaTime*.72f);
        foreach(var s in all){
            if(s.dropped || s.grab.transform.parent!=drawer || s.grab.isSelected)continue;
            if(open && !s.grab.gameObject.activeSelf)s.grab.gameObject.SetActive(true);
            s.grab.enabled=open && (drawer.localPosition-target).sqrMagnitude<.0001f;
        }
    }

    public void Initialize(Action onIncenseLit, Action onCandleLit, Action<string> say, bool useRig)
    {
        hands=useRig;
        upper=incenseDrawer.GetComponent<SanctuaryDrawer>();
        lower=taperDrawer.GetComponent<SanctuaryDrawer>();
        incenseLit = onIncenseLit;
        candleLit = onCandleLit;
        announce = say;
        // Match the visible top of the left bench. Drawer floors already have colliders.
        var top=new GameObject("Plateau physique").transform;
        top.SetParent(incenseDrawer.parent,false);
        top.localPosition=Vector3.up*.882f;
        top.gameObject.AddComponent<BoxCollider>().size=new Vector3(.63f,.054f,.864f);
        incenseClosed = incenseDrawer.localPosition;
        taperClosed = taperDrawer.localPosition;
        sticks=Stock(incenseDrawer,true);
        slats=Stock(taperDrawer,false);
        guide.text = "";
    }

    public void BeginIncense()
    {
        beat = Beat.Incense;
        announce("Aya — Prends un bâton dans le tiroir du haut.\nPlante-le dans le brûle-encens.");
        guide.text = "Tiroir du haut · Encens";
    }

    public void BeginCandle()
    {
        beat = Beat.Candle;
        announce(alight?"Genji — Avec la même lamelle, allume la mèche de la bougie.":"Genji — Reprends une lamelle, passe-la dans les braises et allume la bougie.");
        guide.text = alight?"Lamelle allumée → Bougie":"Reprends une lamelle et allume-la au brasero.";
    }

    private void Update()
    {
        if (announce == null) return;
        if(hands)
        {
            drawerIncenseOpen=upper.Fraction>.46f;
            drawerTaperOpen=lower.Fraction>.46f;
            Present(sticks,upper.Fraction,beat==Beat.Incense && !planted && heldStick==null);
            Present(slats,lower.Fraction,(planted || beat==Beat.Candle) && beat!=Beat.Finished && heldSlat==null);
        }
        else
        {
            Slide(incenseDrawer, incenseClosed, drawerIncenseOpen, sticks);
            Slide(taperDrawer, taperClosed, drawerTaperOpen, slats);
        }

        if (beat == Beat.Incense && incense.isSelected && !planted &&
            CanPlant(incenseBase))
            guide.text = "Relâche le bâton dans le brûle-encens";

        if(desktopTaper && alight && beat==Beat.Candle){
            taper.transform.rotation=Quaternion.Euler(0,0,-66);
            var dest=candleWick.bounds.center-Vector3.right*.025f-taper.transform.up*taperTip.localPosition.y;
            taper.transform.position=Vector3.MoveTowards(taper.transform.position,dest,Time.deltaTime*.74f);
        }
        if (heldSlat!=null && taper.isSelected && (beat == Beat.Incense || beat == Beat.Candle))
        {
            if(!alight){
                heat=Mathf.MoveTowards(heat,Vector3.Distance(taperTip.position,embers.bounds.center+Vector3.up*.025f)<=.075f?1:0,Time.deltaTime*3.8f);
                if(heat>=1)IgniteTaper();
            }
            if (planted && Vector3.Distance(taperTip.position, incenseTip.position) <= .032f) IgniteIncense();
            if (Vector3.Distance(taperTip.position, candleWick.bounds.center) <= .032f) IgniteCandle();
        }
    }


    private void OpenIncenseDrawer()
    {
        if (beat == Beat.Incense) drawerIncenseOpen = true;
    }

    private void OpenTaperDrawer()
    {
        if ((beat != Beat.Incense || !planted) && beat != Beat.Candle) return;
        drawerTaperOpen = true;
        guide.text = "Prends la lamelle.\nApproche sa pointe des braises.";
    }


    private void PlantIncense()
    {
        if (planted || beat != Beat.Incense) return;
        planted = true;
        drawerIncenseOpen = false;
        desktopIncense = false;
        heldStick.physics.Anchor();
        if(hands)StartCoroutine(FixStick(incense));
        else incense.enabled = false;
        heldStick=null;
        incense.transform.SetParent(incenseSeat, false);
        incense.transform.localRotation = Quaternion.identity;
        incense.transform.localPosition = -incenseBase.localPosition;
        announce("Aya — Le bâton est en place. Prends la lamelle dans le tiroir du bas.");
        guide.text = "Tiroir du bas · Tsukegi";
    }

    private System.Collections.IEnumerator FixStick(XRGrabInteractable stick)
    {
        yield return null;
        stick.enabled=false;
        var body=stick.GetComponent<Rigidbody>();
        body.useGravity=false;
        body.isKinematic=true;
        stick.transform.SetParent(incenseSeat,false);
        stick.transform.SetLocalPositionAndRotation(-incenseBase.localPosition,Quaternion.identity);
    }

    private void IgniteTaper()
    {
        if (heldSlat==null || alight || (!planted && beat != Beat.Candle)) return;
        alight = true;
        taperFlame.SetActive(true);
        guide.text = beat==Beat.Candle?"Lamelle allumée → Bougie":"Lamelle allumée → Pointe de l’encens";
    }

    private void IgniteIncense()
    {
        if (beat != Beat.Incense || !planted || !alight) return;
        if(desktopTaper){
            taper.transform.rotation=Quaternion.Euler(0,0,-68);
            taper.transform.position=incenseTip.position+Vector3.left*.012f-taper.transform.up*taperTip.localPosition.y;
        }
        beat = Beat.Waiting;
        incenseGlow.SetActive(true);
        guide.text = "Garde la lamelle pour la bougie";
        incenseLit();
    }

    private void IgniteCandle()
    {
        if (beat != Beat.Candle || !alight) return;
        beat = Beat.Finished;
        taperFlame.SetActive(false);
        alight=false;
        if(desktopTaper && heldSlat!=null){
            Drop(heldSlat);
            desktopTaper=false;heldSlat=null;
        }
        drawerTaperOpen=false;
        guide.text = "";
        candleLit();
    }

    private static Supply Find(Supply[] all, Collider hit)
    {
        foreach(var s in all)if(s.grab.isActiveAndEnabled && s.grab.gameObject==hit.gameObject)return s;
        return null;
    }
    private void OnDestroy(){
        if(sticks==null || slats==null)return;
        foreach(var group in new[]{sticks,slats})foreach(var s in group)
            if(s.dropped && s.grab)Destroy(s.grab.gameObject);
    }
    public void DesktopSelect(Collider hit)
    {
        if (hit == incenseHandle) OpenIncenseDrawer();
        else if (hit == taperHandle) OpenTaperDrawer();
        else if (!planted && beat==Beat.Incense && Find(sticks,hit) is Supply stick)
        {
            Take(stick,true);desktopIncense=true;
            incense.transform.SetParent(transform,true);
            incense.transform.SetPositionAndRotation(new Vector3(-.36f,1.15f,.39f),Quaternion.identity);
            guide.text="Encens en main → Brûle-encens";
        }
        else if (planted && (beat==Beat.Incense || beat==Beat.Candle) && Find(slats,hit) is Supply slat)
        {
            Take(slat,false);desktopTaper=true;
            taper.transform.SetParent(transform,true);
            taper.transform.rotation=Quaternion.Euler(0,0,-58);
            taper.transform.position=embers.bounds.center+new Vector3(.075f,.11f,-.21f)-taper.transform.up*taperTip.localPosition.y;
            guide.text=alight?"Lamelle allumée":"Lamelle en main → Braise";
        }
        else if (hit == incenseBowl && desktopIncense) PlantIncense();
        else if (hit == embers && desktopTaper){
            taper.transform.rotation=Quaternion.Euler(0,0,119);
            taper.transform.position=embers.bounds.center+Vector3.up*.039f-taper.transform.up*taperTip.localPosition.y;
            IgniteTaper();
        }
        else if ((hit == incenseBowl || hit.gameObject == incense.gameObject) && desktopTaper) IgniteIncense();
        else if (hit == candleWick && desktopTaper) IgniteCandle();
    }

    public void DesktopAdvance()
    {
        if (beat == Beat.Incense)
        {
            if (!planted && !drawerIncenseOpen) DesktopSelect(incenseHandle);
            else if (!planted && !desktopIncense && incense.gameObject.activeInHierarchy) DesktopSelect(incense.GetComponent<Collider>());
            else if (!planted && desktopIncense) DesktopSelect(incenseBowl);
            else if (planted && !drawerTaperOpen) DesktopSelect(taperHandle);
            else if (planted && !desktopTaper && taper.gameObject.activeInHierarchy) DesktopSelect(taper.GetComponent<Collider>());
            else if (planted && desktopTaper && !alight) DesktopSelect(embers);
            else if (planted && desktopTaper) DesktopSelect(incenseBowl);
        }
        else if(beat==Beat.Candle && !desktopTaper){
            foreach(var s in slats)if(s.grab.isActiveAndEnabled && !s.dropped){DesktopSelect(s.grab.GetComponent<Collider>());break;}
        }
        else if(beat==Beat.Candle && !alight)DesktopSelect(embers);
        else if (beat == Beat.Candle && desktopTaper)
        {
            DesktopSelect(candleWick);
        }
    }
}
