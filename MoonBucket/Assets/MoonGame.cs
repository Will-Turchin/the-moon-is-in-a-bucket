using UnityEngine;
using System.Collections.Generic;
using Pond;

public sealed class MoonGame : MonoBehaviour
{
    readonly Play session=new Play();
    UnityView view;
    Camera eyes;
    bool locked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin(){
        new GameObject("Pond magic").AddComponent<MoonGame>();
    }
    void Awake(){
        Application.runInBackground=true;Application.targetFrameRate=60;
        eyes=gameObject.AddComponent<Camera>();eyes.nearClipPlane=.045f;eyes.farClipPlane=100;
        eyes.clearFlags=CameraClearFlags.SolidColor;eyes.fieldOfView=65;
        gameObject.AddComponent<AudioListener>();
        view=new UnityView(eyes,gameObject);
    }
    static bool Down(KeyCode key)=>Input.GetKeyDown(key);
    static int Held(KeyCode key)=>Input.GetKey(key)?1:0;
    void Update(){
        Vector3 mouse=Input.mousePosition;
        float uiScale=Mathf.Min(Screen.width/1152f,Screen.height/720f);
        float uiX=(Screen.width-1152*uiScale)*.5f,uiY=(Screen.height-720*uiScale)*.5f;
        int digit=0;
        foreach(char c in Input.inputString)if(c>='0' && c<='9')digit=c-'0'+1;
        var k=new Keys{controller=Down(KeyCode.P),host=Down(KeyCode.H),join=Down(KeyCode.J),menu=Down(KeyCode.Escape),
            roll=Down(KeyCode.N),back=Down(KeyCode.Backspace),digit=digit,
            focus=Application.isFocused,click=Input.GetMouseButtonDown(0),mouseX=(mouse.x-uiX)/uiScale,mouseY=(Screen.height-mouse.y-uiY)/uiScale,
            help=Down(KeyCode.Tab),techPage=Down(KeyCode.T),techBuy=Down(KeyCode.U),
            dx=Input.GetAxisRaw("Mouse X")*1.65f,dy=Input.GetAxisRaw("Mouse Y")*1.65f,
            controls=new Orders{x=Held(KeyCode.D)-Held(KeyCode.A),z=Held(KeyCode.W)-Held(KeyCode.S),
                attack=Input.GetMouseButton(0),jump=Down(KeyCode.Space),use=Down(KeyCode.E),
                build=Down(KeyCode.B),upgrade=Down(KeyCode.U),drop=Down(KeyCode.Q),crank=Input.GetKey(KeyCode.F)}};
        session.Frame(k,Time.unscaledDeltaTime);
        if(locked!=session.CaptureMouse || (locked && Cursor.lockState!=CursorLockMode.Locked)){
            locked=session.CaptureMouse;Cursor.visible=!locked;Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;
        }
        if(session.quit)Application.Quit();
        if(session.toggleSound||Down(KeyCode.M))AudioListener.volume=AudioListener.volume>0?0:1;
        if(session.toggleMusic||Down(KeyCode.K))view.ToggleMusic();
        view.Prepare(session,Time.unscaledDeltaTime);
        view.Position();
        view.Scene(session);
    }
    void OnGUI(){
        if(Event.current.type!=EventType.Repaint || view==null)return;
        float scale=Mathf.Min(Screen.width/1152f,Screen.height/720f);
        var old=GUI.matrix;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1152*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,Vector3.one*scale);
        view.hudHeight=Screen.height/scale;view.Hud(session);GUI.matrix=old;
    }
    void OnDestroy(){
        session.Dispose();view?.Release();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
}

class UnityView : View
{
    readonly Dictionary<string,Mesh> assets=new Dictionary<string,Mesh>();
    readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
    readonly Material opaque,veil;
    readonly AudioSource[] effects=new AudioSource[24],streams=new AudioSource[Score.Tracks.Length];
    int voice;
    public void ToggleMusic()=>score.MusicOff=!score.MusicOff;
    readonly Camera main,hands;
    Texture2D page;
    int pass;
    readonly Vector4[] lights=new Vector4[12];
    public static Vector3 Vec(V p)=>new Vector3(p.x,p.y,p.z);
    public UnityView(Camera cam,GameObject host){
        main=cam;
        hands=new GameObject("Tools").AddComponent<Camera>();
        hands.transform.SetParent(cam.transform,false);
        hands.CopyFrom(cam);hands.depth=cam.depth+1;
        hands.clearFlags=CameraClearFlags.Depth;
        hands.cullingMask=1<<30;main.cullingMask=~(1<<30);
        opaque=new Material(Resources.Load<Shader>("Lantern"));
        veil=new Material(Resources.Load<Shader>("Firefly")){renderQueue=3000};
        for(int i=0;i<effects.Length;i++)effects[i]=host.AddComponent<AudioSource>();
        foreach(var clip in Resources.LoadAll<AudioClip>("Grove"))sounds[clip.name]=clip;
        foreach(Track t in Score.Tracks){
            var source=streams[(int)t]=host.AddComponent<AudioSource>();
            source.playOnAwake=false;source.loop=Score.Loop(t);
            if(sounds.TryGetValue(Score.File(t),out var clip))source.clip=clip;
        }
        Load(Resources.Load<TextAsset>("Grove/folio").bytes,Resources.Load<TextAsset>("Grove/vellum").bytes);
    }
    public void Position(){
        main.transform.SetPositionAndRotation(Vec(eye),Quaternion.LookRotation(Vec(dir)));
        main.backgroundColor=eye.y< -4?new Color32(57,36,71,255):new Color32(116,127,197,255);
    }
    protected override void MixTrack(Track track,float volume,float? startAt,bool stop){
        var source=streams[(int)track];
        source.volume=volume;
        if(stop)source.Stop();
        else if(startAt.HasValue && source.clip!=null){
            if(startAt.Value>0)source.time=startAt.Value%source.clip.length;
            source.Play();
        }
    }
    protected override void Cue(string id,float volume,float pitch=1,float pan=0){
        if(!sounds.TryGetValue(id,out var clip))return;
        for(int i=0;i<effects.Length && effects[voice].isPlaying;i++)voice=(voice+1)%effects.Length;
        var source=effects[voice];voice=(voice+1)%effects.Length;
        source.pitch=pitch;source.panStereo=pan;source.volume=volume;
        source.clip=clip;source.Play();
    }
    protected override void Upload(string id,V[] p,V[] normals,uint[] colors){
        if(assets.TryGetValue(id,out var old))Object.Destroy(old);
        var vertices=new Vector3[p.Length];var ns=new Vector3[p.Length];
        var cs=new Color32[p.Length];var ix=new int[p.Length];
        for(int i=0;i<p.Length;i++){
            uint c=colors[i];
            vertices[i]=Vec(p[i]);ns[i]=Vec(normals[i]);
            cs[i]=new Color32((byte)c,(byte)(c>>8),(byte)(c>>16),(byte)(c>>24));ix[i]=i;
        }
        var mesh=new Mesh{name=id,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.vertices=vertices;mesh.normals=ns;mesh.colors32=cs;mesh.triangles=ix;
        mesh.RecalculateBounds();mesh.UploadMeshData(true);assets[id]=mesh;
    }
    protected override void Layer(int layer){pass=layer;}
    protected override void Light(V p,float[] lamps){
        for(int i=0;i<12;i++)lights[i]=new Vector4(lamps[4*i],lamps[4*i+1],lamps[4*i+2],lamps[4*i+3]);
        foreach(var material in new[]{opaque,veil}){
            material.SetVector("eye",Vec(p));material.SetVectorArray("lamps",lights);
        }
    }
    protected override void Stamp(string id,Pond.Pose t){
        var mat=pass==1||pass==3?veil:opaque;
        var matrix=new Matrix4x4(Vec(t.x),Vec(t.y),Vec(t.z),new Vector4(t.p.x,t.p.y,t.p.z,1));
        var rp=new RenderParams(mat){camera=pass>=2?hands:main,layer=pass>=2?30:0};
        Graphics.RenderMesh(rp,assets[id],0,matrix);
    }
    protected override void Atlas(byte[] data){
        page=new Texture2D(2048,1024,TextureFormat.RGBA32,false);
        page.LoadRawTextureData(data);page.Apply(false,true);
    }
    protected override void Blit(float u,float v,float w,float h,float x,float y,float width,float height,int tint){
        GUI.color=new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,255);
        GUI.DrawTextureWithTexCoords(new Rect(x,y,width,height),page,new Rect(u/2048,(v+h)/1024,w/2048,-h/1024));
        GUI.color=Color.white;
    }
    public void Release(){
        foreach(var mesh in assets.Values)Object.Destroy(mesh);
        Object.Destroy(opaque);Object.Destroy(veil);Object.Destroy(page);
    }
}
