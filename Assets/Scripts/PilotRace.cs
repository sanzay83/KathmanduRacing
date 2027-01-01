using System;
using UnityEngine;

public sealed class PilotRace : MonoBehaviour
{
    [Serializable] class Route { public ValleyMap.Point[] points; }
    enum Phase { Ready, Racing, Exploring, Finished }
    Phase phase;
    TileStreamer tiles;
    Texture2D map;
    Vector3 safePoint, safeForward;
    float messageUntil;
    bool expanded;
    public bool Exploring => phase == Phase.Exploring;
    Rect Gas => new Rect(Width-125,Height-83,105,62);
    Rect Reverse => new Rect(Width-340,Height-83,80,62);
    Rect RoamBrake => new Rect(Width-250,Height-83,115,62);
    PilotCar car;
    Camera chase;
    Transform beacon;
    ValleyMap.Point[] route;
    int next;
    float elapsed, best;
    bool credits;
    string creditText;
    Vector2 scroll;
    float Scale => Mathf.Min(Screen.width / 800f, Screen.height / 450f);
    float Width => Screen.width / Scale;
    float Height => Screen.height / Scale;
    Rect Left => new Rect(20, Height-83, 82, 62);
    Rect Right => new Rect(112, Height-83, 82, 62);
    Rect Brake => new Rect(Width-130, Height-83, 110, 62);

    static Material Mat(string name) => Resources.Load<Material>("Racing/" + name);

    void Awake()
    {
        Application.targetFrameRate = 60;
        var data = Resources.Load<TextAsset>("Racing/NagPokhari");
        route = JsonUtility.FromJson<Route>(data.text).points;
        creditText = Resources.Load<TextAsset>("Racing/Credits").text;
        best = PlayerPrefs.GetFloat("NagPokhariBest", 0);
        car = new GameObject("Pilot car").AddComponent<PilotCar>();
        car.Assemble();
        map = Resources.Load<Texture2D>("Racing/Roam");
        var template = new GameObject("Building renderer").AddComponent<ValleyMap>();
        template.enabled = false;
        template.roadMaterial = Mat("Asphalt");
        template.footprintMaterial = Mat("Brick");
        template.previewUnknownHeights = true;
        tiles = new GameObject("Kathmandu map").AddComponent<TileStreamer>();
        tiles.rendererPrefab = template;
        tiles.player = car.transform;
        tiles.proceduralShops = true;
        tiles.terrainMaterial = Mat("Terrain");
        chase = new GameObject("Chase camera").AddComponent<Camera>();
        chase.tag = "MainCamera";
        chase.gameObject.AddComponent<AudioListener>();
        chase.clearFlags = CameraClearFlags.SolidColor;
        chase.backgroundColor = new Color(0.65f,0.77f,0.83f);
        chase.farClipPlane = 700;
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.25f;
        sun.transform.rotation = Quaternion.Euler(48,-36,0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.68f,.68f,.70f);
        var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "Next checkpoint";
        marker.GetComponent<Collider>().enabled = false;
        marker.GetComponent<Renderer>().sharedMaterial = Mat("Marker");
        beacon = marker.transform;
        beacon.localScale = Vector3.one * 0.85f;
        ResetRace();
        tiles.InitializeAtPlayer();
        UpdateCamera(1f);
    }

    void ResetRace()
    {
        next = 1;
        elapsed = 0;
        phase = Phase.Ready;
        car.Driving = false;
        car.Throttle = 1;
        expanded = false;
        messageUntil = 0;
        PlaceAtLastGate();
        tiles.StreamAt(car.Body.position);
        beacon.gameObject.SetActive(true);
        MoveBeacon();
    }

    void PlaceAtLastGate() => car.Place(route[next-1].V, route[next].V-route[next-1].V);
    void MoveBeacon() => beacon.position = route[next].V + Vector3.up * 2.2f;

    bool Pressed(Rect rect)
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            var touch = Input.GetTouch(i);
            if (touch.phase != TouchPhase.Canceled && touch.phase != TouchPhase.Ended && Contains(rect,touch.position))
                return true;
        }
        return Input.touchCount == 0 && Input.GetMouseButton(0) && Contains(rect, Input.mousePosition);
    }

    bool Contains(Rect rect, Vector2 point) => rect.Contains(new Vector2(point.x, Screen.height-point.y)/Scale);

    public void Explore()
    {
        ResetRace();
        phase = Phase.Exploring;
        beacon.gameObject.SetActive(false);
        safePoint = route[0].V;
        safeForward = route[1].V-safePoint;
        car.Driving = true;
        car.Throttle = 0;
    }

    void UpdateRoam()
    {
        bool gas = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) || Pressed(Gas);
        bool reverse = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) || Pressed(Reverse);
        car.Braking = Input.GetKey(KeyCode.Space) || Pressed(RoamBrake);
        car.Throttle = (gas ? 1 : 0) - (reverse ? 1 : 0);
        Vector3 p = car.Body.position;
        Vector3 lead = Vector3.ClampMagnitude(car.Body.velocity*.35f,8f);
        if (!tiles.HasGround(p) || !tiles.HasGround(p+lead) || p.y < -100)
        {
            Recover();
            messageUntil = Time.time+2.5f;
            return;
        }
        if (Input.GetKeyDown(KeyCode.R)) { Recover(); return; }
        if (Input.GetKeyDown(KeyCode.M)) expanded = !expanded;
        if ((p-safePoint).sqrMagnitude > 100 && car.transform.up.y > .85f &&
            Physics.Raycast(p+Vector3.up*1.5f,Vector3.down,out var hit,4f,1 << 0)
            && hit.collider.GetComponent<RoadSurface>())
        {
            safePoint = hit.point;
            safeForward = car.transform.forward;
        }
    }

    void Update()
    {
        if (phase != Phase.Racing && !Exploring) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { ResetRace(); return; }
        bool left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) || Pressed(Left);
        bool right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) || Pressed(Right);
        car.Steering = (right ? 1 : 0) - (left ? 1 : 0);
        if (Exploring) { UpdateRoam(); return; }
        car.Braking = Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.Space) || Pressed(Brake);
        elapsed += Time.deltaTime;
        var position = car.Body.position;
        var target = route[next].V;
        var start = route[next-1].V;
        var segment = target-start;
        var nearest = start + segment * Mathf.Clamp01(Vector3.Dot(position-start,segment)/Mathf.Max(.001f,segment.sqrMagnitude));
        if (Vector3.Distance(position,nearest)>14 || Input.GetKeyDown(KeyCode.R))
        {
            Recover();
            return;
        }
        if (Vector3.Distance(position,target)>3.4f) return;
        if (++next < route.Length) { MoveBeacon(); return; }
        phase = Phase.Finished;
        car.Driving = false;
        beacon.gameObject.SetActive(false);
        if (best == 0 || elapsed < best)
        {
            best = elapsed;
            PlayerPrefs.SetFloat("NagPokhariBest",best);
            PlayerPrefs.Save();
        }
    }

    void Recover()
    {
        if (Exploring)
        {
            car.Place(safePoint,safeForward);
            car.Throttle = 0;
        }
        else { PlaceAtLastGate(); elapsed += 2; }
        tiles.StreamAt(car.Body.position);
        UpdateCamera(1);
    }

    void RoamHud()
    {
        float w = expanded ? (Height-120)*.8f : 128;
        Rect rect = new Rect(16,10,w,w*1.25f);
        GUI.DrawTexture(rect,map);
        Vector3 p = car.Body.position;
        Vector2 pin = new Vector2(rect.x+(p.x+512)*w/1024,rect.y+(256-p.z)*w/1024);
        var saved = GUI.matrix;
        GUIUtility.RotateAroundPivot(car.transform.eulerAngles.y,pin);
        GUI.color = new Color(1,.43f,.16f);
        GUI.DrawTexture(new Rect(pin.x-6,pin.y-6,12,12),Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(pin.x-2,pin.y-11,4,8),Texture2D.whiteTexture);
        GUI.matrix = saved;
        if (GUI.Button(rect,GUIContent.none,GUIStyle.none)) expanded = !expanded;
        GUI.Box(new Rect(Width/2-115,12,230,38),$"Open world   ·   {car.Body.velocity.magnitude*3.6f:F0} km/h");
        if (Time.time < messageUntil) GUI.Box(new Rect(Width/2-150,55,300,32),"Map edge reached · Back on the road");
        GUI.Box(Left,"◀"); GUI.Box(Right,"▶");
        GUI.Box(Reverse,"REV"); GUI.Box(RoamBrake,"BRAKE"); GUI.Box(Gas,"GAS");
    }
    void LateUpdate() => UpdateCamera(1-Mathf.Exp(-8*Time.deltaTime));
    void UpdateCamera(float follow)
    {
        var forward = Vector3.ProjectOnPlane(car.transform.forward,Vector3.up).normalized;
        var target = car.transform.position + Vector3.up*1.35f;
        var behind = Vector3.Lerp(chase.transform.position, target - forward*7 + Vector3.up*2.9f,follow);
        if (Physics.Linecast(target,behind,out var obstruction,1 << 0))
            behind = obstruction.point + obstruction.normal*.35f;
        chase.transform.position = behind;
        chase.transform.LookAt(target+forward*3);
    }

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale,Scale,1));
        if (Exploring || phase == Phase.Racing)
        {
            if (GUI.Button(new Rect(Width-218,12,98,40),"Menu")) { ResetRace(); return; }
            if (GUI.Button(new Rect(Width-110,12,96,40),Exploring ? "Recover" : "Recover +2 s")) Recover();
            if (Exploring) { RoamHud(); return; }
        }
        GUI.Box(new Rect(12,10,245,54), $"Nag Pokhari Sadak  ·  {elapsed:F1} s\n{car.Body.velocity.magnitude*3.6f:F0} km/h    •    Gate {Mathf.Min(next,route.Length-1)}/{route.Length-1}");
        if (phase == Phase.Racing)
        {
            GUI.Box(Left,"◀"); GUI.Box(Right,"▶"); GUI.Box(Brake,"BRAKE");

            return;
        }
        var panel = new Rect((Width-440)/2,(Height-296)/2,440,296);
        GUILayout.BeginArea(panel,GUI.skin.box);
        if (credits)
        {
            scroll = GUILayout.BeginScrollView(scroll);
            GUILayout.Label(creditText);
            GUILayout.EndScrollView();
            if (GUILayout.Button("Back",GUILayout.Height(36))) credits = false;
        }
        else
        {
            GUILayout.Label(phase == Phase.Finished ? $"Finish   {elapsed:F2} s" : "Kathmandu Racing");
            GUILayout.Label("Nag Pokhari Sadak   •   451 m time trial");
            GUILayout.Label("Follow the gold checkpoints. Acceleration is automatic.\nUse the arrow keys or the screen controls to steer and brake.");
            if (best > 0) GUILayout.Label($"Personal best   {best:F2} s");
            if (GUILayout.Button(phase == Phase.Finished ? "Race again" : "Start race",GUILayout.Height(44)))
            { ResetRace(); phase = Phase.Racing; car.Driving = true; }
            if (GUILayout.Button("Open world  ·  Explore Kathmandu",GUILayout.Height(44))) Explore();
            GUILayout.Label("Valley GT   •   Gas W   •   Reverse S   •   Brake Space   •   Map M");
            if (GUILayout.Button("Map credits · © OpenStreetMap contributors")) credits = true;
        }
        GUILayout.EndArea();
    }
}
