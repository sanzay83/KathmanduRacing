using System;
using UnityEngine;

public sealed class PilotRace : MonoBehaviour
{
    [Serializable] class Route { public ValleyMap.Point[] points; }
    enum Phase { Ready, Racing, Finished }
    Phase phase;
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
        car.Assemble(Mat("Paint"), Mat("Glass"), Mat("Rubber"));
        var template = new GameObject("Building renderer").AddComponent<ValleyMap>();
        template.enabled = false;
        template.roadMaterial = Mat("Asphalt");
        template.footprintMaterial = Mat("Brick");
        template.previewUnknownHeights = true;
        var tiles = new GameObject("Kathmandu map").AddComponent<TileStreamer>();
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
        PlaceAtLastGate();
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

    void Update()
    {
        if (phase != Phase.Racing) return;
        bool left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) || Pressed(Left);
        bool right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) || Pressed(Right);
        car.Steering = (right ? 1 : 0) - (left ? 1 : 0);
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

    void Recover() { PlaceAtLastGate(); elapsed += 2; }
    void LateUpdate() => UpdateCamera(1-Mathf.Exp(-8*Time.deltaTime));
    void UpdateCamera(float follow)
    {
        var forward = Vector3.ProjectOnPlane(car.transform.forward,Vector3.up).normalized;
        var target = car.transform.position + Vector3.up;
        chase.transform.position = Vector3.Lerp(chase.transform.position, target - forward*6 + Vector3.up*2.5f,follow);
        chase.transform.LookAt(target+forward*3);
    }

    void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale,Scale,1));
        GUI.Box(new Rect(12,10,245,54), $"Nag Pokhari Sadak  ·  {elapsed:F1} s\n{car.Body.velocity.magnitude*3.6f:F0} km/h    •    Gate {Mathf.Min(next,route.Length-1)}/{route.Length-1}");
        if (phase == Phase.Racing)
        {
            GUI.Box(Left,"◀"); GUI.Box(Right,"▶"); GUI.Box(Brake,"BRAKE");
            if (GUI.Button(new Rect(Width-110,12,96,40),"Recover +2 s")) Recover();
            return;
        }
        var panel = new Rect((Width-440)/2,(Height-235)/2,440,235);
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
            if (GUILayout.Button("Map credits · © OpenStreetMap contributors")) credits = true;
        }
        GUILayout.EndArea();
    }
}
