using UnityEngine;

public sealed class PilotCar : MonoBehaviour
{
    public Rigidbody Body { get; private set; }
    public bool Driving { get; set; }
    public float Steering { get; set; }
    public bool Braking { get; set; }
    readonly WheelCollider[] wheels = new WheelCollider[4];
    ValleyGT model;
    public float Throttle { get; set; } = 1f;

    public void Assemble()
    {
        Body = gameObject.AddComponent<Rigidbody>();
        Body.mass = 2110f;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Body.centerOfMass = new Vector3(0f, -0.1f, 0.03f);
        gameObject.layer = 2; // Ignore Raycast so recovery probes reach the road.
        var hull = gameObject.AddComponent<BoxCollider>();
        hull.center = new Vector3(0, .42f, 0);
        hull.size = new Vector3(1.88f, 1.17f, 4.68f);
        model = gameObject.AddComponent<ValleyGT>();
        model.Assemble(wheels);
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
        float forwardSpeed = Vector3.Dot(Body.velocity,transform.forward);
        bool stopping = Braking || !Driving || forwardSpeed*Throttle < -.5f;
        float limit = Throttle < 0 ? 8f : 23f;
        for (int i = 0; i < wheels.Length; i++)
        {
            var wheel = wheels[i];
            wheel.steerAngle = i < 2 ? Steering * Mathf.Lerp(30, 13, speed / 22f) : 0;
            wheel.motorTorque = stopping ? 0 : Throttle*960*Mathf.Clamp01(1-speed/limit);
            wheel.brakeTorque = stopping ? 2900 : Throttle==0 ? 125 : 0;
        }
    }

    void LateUpdate()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            model.Pose(i,wheels[i]);
        }
    }
}
