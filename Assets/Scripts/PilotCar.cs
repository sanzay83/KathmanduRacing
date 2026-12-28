using UnityEngine;

public sealed class PilotCar : MonoBehaviour
{
    public Rigidbody Body { get; private set; }
    public bool Driving { get; set; }
    public float Steering { get; set; }
    public bool Braking { get; set; }
    readonly WheelCollider[] wheels = new WheelCollider[4];
    readonly Transform[] models = new Transform[4];

    public void Assemble(Material paint, Material glass, Material rubber)
    {
        Body = gameObject.AddComponent<Rigidbody>();
        Body.mass = 1100f;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Body.centerOfMass = new Vector3(0f, -0.1f, 0.03f);
        var hull = gameObject.AddComponent<BoxCollider>();
        hull.center = new Vector3(0, 0.35f, 0);
        hull.size = new Vector3(1.56f, 0.57f, 3.65f);
        Part("Body", PrimitiveType.Cube, hull.center, hull.size, paint);
        Part("Cabin", PrimitiveType.Cube, new Vector3(0,0.82f,-0.17f), new Vector3(1.31f,0.5f,1.74f), glass);
        Part("Roof", PrimitiveType.Cube, new Vector3(0,1.08f,-0.17f), new Vector3(1.34f,0.07f,1.72f), paint);
        for (int i = 0; i < wheels.Length; i++)
        {
            var mount = new GameObject("Suspension " + i).transform;
            mount.SetParent(transform, false);
            mount.localPosition = new Vector3(i % 2 == 0 ? -0.77f : 0.77f, 0.18f, i < 2 ? 1.18f : -1.18f);
            var wheel = mount.gameObject.AddComponent<WheelCollider>();
            wheel.radius = 0.31f;
            wheel.suspensionDistance = 0.25f;
            wheel.mass = 20;
            wheel.ConfigureVehicleSubsteps(5f, 6, 4);
            wheels[i] = wheel;
            models[i] = Part("Tyre " + i, PrimitiveType.Cylinder, mount.localPosition,
                new Vector3(0.62f,0.10f,0.62f), rubber);
        }
    }

    Transform Part(string label, PrimitiveType shape, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(shape);
        part.name = label;
        var collider = part.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        part.transform.SetParent(transform, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part.transform;
    }

    public void Place(Vector3 point, Vector3 forward)
    {
        Body.velocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        Body.position = point + Vector3.up * 0.55f;
        Body.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(forward, Vector3.up));
        Steering = 0;
        Braking = false;
    }

    void FixedUpdate()
    {
        float speed = Body.velocity.magnitude;
        for (int i = 0; i < wheels.Length; i++)
        {
            var wheel = wheels[i];
            wheel.steerAngle = i < 2 ? Steering * Mathf.Lerp(30, 13, speed / 22f) : 0;
            wheel.motorTorque = Driving && !Braking ? 330 * Mathf.Clamp01(1-speed/23) : 0;
            wheel.brakeTorque = !Driving || Braking ? 1900 : 0;
        }
    }

    void LateUpdate()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            wheels[i].GetWorldPose(out var position, out var rotation);
            models[i].SetPositionAndRotation(position, rotation * Quaternion.Euler(0,0,90));
        }
    }
}
