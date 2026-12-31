using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;
using Pond;

public sealed class MoonGame : MonoBehaviour
{
    readonly Play session=new Play{cinematics=true,smooth=true};
    bool full;
    UnityView view;
    Camera eyes;
    bool locked,closing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin(){
        new GameObject("Pond magic").AddComponent<MoonGame>();
    }
    void Awake(){
        session.settings=Settings.Load();full=Screen.fullScreen;
        Application.runInBackground=true;Application.targetFrameRate=60;
        eyes=gameObject.AddComponent<Camera>();eyes.nearClipPlane=.045f;eyes.farClipPlane=420;
        eyes.clearFlags=CameraClearFlags.SolidColor;eyes.fieldOfView=65;
        gameObject.AddComponent<AudioListener>();
        view=new UnityView(eyes,gameObject);
        Application.wantsToQuit+=MayQuit;
        session.Remember(new Saves());
    }
    // Closing the window goes through the session, which asks first if a night would be lost.
    bool MayQuit(){if(session.quit)return true;closing=true;return false;}
    static readonly KeyCode[] arrows={KeyCode.RightArrow,KeyCode.LeftArrow,KeyCode.DownArrow,KeyCode.UpArrow};
    static readonly KeyCode[] keypad={KeyCode.KeypadPeriod,KeyCode.KeypadDivide,KeyCode.KeypadMultiply,KeyCode.KeypadMinus,KeyCode.KeypadPlus,KeyCode.KeypadEnter};
    static readonly KeyCode[] editing={KeyCode.Escape,KeyCode.Return,KeyCode.Tab,KeyCode.Backspace,KeyCode.Insert,KeyCode.Delete};
    static readonly KeyCode[] paging={KeyCode.PageUp,KeyCode.PageDown,KeyCode.Home,KeyCode.End};
    static readonly KeyCode[] shifts={KeyCode.LeftShift,KeyCode.LeftControl,KeyCode.LeftAlt,KeyCode.None,KeyCode.RightShift,KeyCode.RightControl,KeyCode.RightAlt};
    // Settings stores raylib's key codes. Punctuation and digits already match.
    static KeyCode Code(int c)=>c<8?KeyCode.Mouse0+(c-1):c>='A'&&c<='Z'?KeyCode.A+(c-'A'):c<256?(KeyCode)c:
        c<262?editing[c-256]:c<266?arrows[c-262]:c<270?paging[c-266]:c==280?KeyCode.CapsLock:c>=290&&c<=300?KeyCode.F1+(c-290):
        c>=320&&c<330?KeyCode.Keypad0+(c-320):c>=330&&c<336?keypad[c-330]:c>=340&&c<347?shifts[c-340]:KeyCode.None;
    static bool Down(int code)=>Input.GetKeyDown(Code(code));
    static bool Held(int code)=>Input.GetKey(Code(code));
    static bool Down(KeyCode key)=>Input.GetKeyDown(key);
    void Update(){
        Vector3 mouse=Input.mousePosition;
        float uiScale=Mathf.Min(Screen.width/1152f,Screen.height/720f);
        float uiX=(Screen.width-1152*uiScale)*.5f,uiY=(Screen.height-720*uiScale)*.5f;
        int digit=0;
        char typed='\0';
        foreach(char c in Input.inputString){typed=c;if(c>='0' && c<='9')digit=c-'0'+1;}
        int any=0;
        if(Input.anyKeyDown)foreach(int code in Settings.Codes)if(Down(code)){any=code;break;}
        if(any==0&&Input.anyKeyDown)any=-1;    // A key Settings cannot name.
        var k=new Keys{close=closing,accept=Down(KeyCode.Return),confirm=Down(KeyCode.Return)||Down(KeyCode.KeypadEnter)||Down(KeyCode.Space),menu=Down(KeyCode.Escape),
            back=Down(KeyCode.Backspace),digit=digit,typed=typed,pressed=any,drag=Input.GetMouseButton(0),
            paste=(Input.GetKey(KeyCode.LeftControl)||Input.GetKey(KeyCode.RightControl)||Input.GetKey(KeyCode.LeftCommand)||Input.GetKey(KeyCode.RightCommand)) && Down(KeyCode.V)?GUIUtility.systemCopyBuffer:null,
            focus=Application.isFocused,click=Input.GetMouseButtonDown(0),mouseX=(mouse.x-uiX)/uiScale,mouseY=(Screen.height-mouse.y-uiY)/uiScale,
            dx=Input.GetAxisRaw("Mouse X")*1.65f,dy=Input.GetAxisRaw("Mouse Y")*1.65f};
        closing=false;
        session.settings.Read(ref k,Down,Held);
        if(full!=session.settings.fullscreen){
            full=!full;
            if(full)Screen.SetResolution(Display.main.systemWidth,Display.main.systemHeight,FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(1280,800,FullScreenMode.Windowed);
        }
        session.Frame(k,Time.unscaledDeltaTime);
        if(locked!=session.CaptureMouse || (locked && Cursor.lockState!=CursorLockMode.Locked)){
            locked=session.CaptureMouse;Cursor.visible=!locked;Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;
        }
        if(session.quit)Application.Quit();
        view.Prepare(session,Time.unscaledDeltaTime);
        AudioListener.volume=session.settings.Master;
        view.Position();
        view.Mirror(session);
        view.Umbra(session);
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
        Application.wantsToQuit-=MayQuit;session.Dispose();view?.Release();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
}

class UnityView : View
{
    readonly Dictionary<string,Mesh> assets=new Dictionary<string,Mesh>();
    readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
    readonly Material opaque,veil,lunar;
    readonly Camera probe;
    readonly RenderTexture mirror,umbra;
    readonly Material caster;
    readonly CommandBuffer shades=new CommandBuffer{name="Firelight shadows"};
    readonly Mesh wipe;
    bool shading;
    Texture2D relief,ripples;
    readonly AudioSource[] effects=new AudioSource[24],streams=new AudioSource[Score.Tracks.Length];
    int voice;
    readonly Camera main,hands;
    bool mirroring;
    Texture2D page;
    int pass;
    readonly Vector4[] lights=new Vector4[Lamps*2];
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
        lunar=new Material(Resources.Load<Shader>("Lunar"));
        // Looks straight up from the bucket so the water can reflect the live clearing.
        mirror=new RenderTexture(1024,1024,24){wrapMode=TextureWrapMode.Clamp};
        probe=new GameObject("Bucket mirror").AddComponent<Camera>();
        probe.CopyFrom(cam);probe.targetTexture=mirror;probe.fieldOfView=140;probe.aspect=1;
        probe.depth=cam.depth-1;probe.cullingMask=1<<29;probe.enabled=false;
        probe.transform.SetPositionAndRotation(Vec(ProbeEye),Quaternion.LookRotation(Vector3.up,Vector3.back));
        probe.backgroundColor=new Color32(43,42,85,255);
        main.cullingMask&=~(1<<29);hands.cullingMask=1<<30;
        ripples=new Texture2D(Pond.Moon.N,Pond.Moon.N,TextureFormat.RGBAFloat,false,true){wrapMode=TextureWrapMode.Clamp};
        lunar.SetTexture("texture1",ripples);lunar.SetTexture("texture2",mirror);
        // Distances from each flame in the house, read back by the forest shader.
        caster=new Material(Resources.Load<Shader>("Umbra"));
        umbra=new RenderTexture(Atlas4k,Atlas4k,24,RenderTextureFormat.RFloat){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};
        wipe=new Mesh{vertices=new[]{new Vector3(-1,-1),new Vector3(-1,1),new Vector3(1,1),new Vector3(1,-1)},triangles=new[]{0,1,2,0,2,3}};
        opaque.SetTexture("texture1",umbra);veil.SetTexture("texture1",umbra);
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
        main.fieldOfView=lens;
        main.backgroundColor=eye.y< -4?new Color32(57,36,71,255):new Color32(116,127,197,255);
    }
    protected override void MixTrack(Track track,float volume,float? startAt,bool stop){
        var source=streams[(int)track];
        source.volume=volume*settings.Level(track);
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
        source.pitch=pitch;source.panStereo=pan;source.volume=volume*settings.Effects;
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
    public void Mirror(Play app){
        probe.enabled=Reflecting;
        if(!Reflecting)return;
        mirroring=true;Reflect(app);mirroring=false;
    }
    protected override void Relief(byte[] rgba,int w,int h){
        relief=new Texture2D(w,h,TextureFormat.RGBA32,false,true){wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
        relief.LoadRawTextureData(rgba);relief.Apply(false,true);lunar.SetTexture("texture0",relief);
    }
    static readonly string[] lunarNames={"eye","axisX","axisY","axisZ","orb","pool","glow","mood"};
    protected override void Pool(float[] texels,int n,float[] u){
        ripples.SetPixelData(texels,0);ripples.Apply(false,false);
        for(int i=0;i<8;i++)lunar.SetVector(lunarNames[i],new Vector4(u[i*4],u[i*4+1],u[i*4+2],u[i*4+3]));
    }
    protected override void Light(V p,float[] lamps,float[] moon){
        for(int i=0;i<Lamps*2;i++)lights[i]=new Vector4(lamps[4*i],lamps[4*i+1],lamps[4*i+2],lamps[4*i+3]);
        foreach(var material in new[]{opaque,veil}){
            material.SetVector("moon",new Vector4(moon[0],moon[1],moon[2],moon[3]));
            material.SetVector("moonTint",new Vector4(moon[4],moon[5],moon[6],moon[7]));
            material.SetVector("moonLean",new Vector4(moon[8],moon[9],moon[10],moon[11]));
            material.SetFloat("clarity",moon[12]);
            material.SetVector("hearth",new Vector4(moon[16],moon[17],moon[18],moon[19]));
            material.SetVector("eye",Vec(p));material.SetVectorArray("lamps",lights);
        }
    }
    public void Umbra(Play app)=>Shades(app);
    protected override void OpenShade(){shades.Clear();shades.SetRenderTarget(umbra);shading=true;}
    protected override void ShadeSquare(int x,int y,int size,V light,V right,V up,V ahead,float near){
        shades.SetGlobalVector("beam",Vec(light));shades.SetGlobalVector("beamX",Vec(right));
        shades.SetGlobalVector("beamY",Vec(up));shades.SetGlobalVector("beamZ",Vec(ahead));
        shades.SetGlobalVector("window1",new Vector4(x,y,size,near));
        shades.DrawMesh(wipe,Matrix4x4.identity,caster,0,1);
    }
    protected override void CloseShade(){shading=false;Graphics.ExecuteCommandBuffer(shades);}
    protected override void Stamp(string id,Pond.Pose t){
        if(Noted(id,t))return;
        var mat=pass==5?lunar:pass==1||pass==3?veil:opaque;
        bool held=pass>=2&&pass<5;
        var matrix=new Matrix4x4(Vec(t.x),Vec(t.y),Vec(t.z),new Vector4(t.p.x,t.p.y,t.p.z,1));
        if(shading){shades.DrawMesh(assets[id],matrix,caster,0,0);return;}
        var rp=new RenderParams(mat){camera=mirroring?probe:held?hands:main,layer=mirroring?29:held?30:0};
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
        Object.Destroy(opaque);Object.Destroy(caster);Object.Destroy(umbra);Object.Destroy(wipe);shades.Release();Object.Destroy(veil);Object.Destroy(lunar);Object.Destroy(relief);Object.Destroy(ripples);
        probe.targetTexture=null;Object.Destroy(probe.gameObject);Object.Destroy(mirror);Object.Destroy(page);
    }
}
