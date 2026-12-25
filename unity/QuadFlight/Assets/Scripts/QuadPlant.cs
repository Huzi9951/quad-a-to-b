using UnityEngine;

/// <summary>
/// Rigid-body quad. Gravity stays on. Each motor pushes at its own
/// position. The guide writes throttle commands, never the velocity.
/// Numbers are the build in docs/drone-build.md.
/// </summary>
public class QuadPlant : MonoBehaviour
{
    public const float MassKg = 0.6652f;
    public const float Gravity = 9.80665f;
    public const float AirDensity = 1.225f;
    public const float PropRadius = 0.0659f;
    public const float VoltageRef = 25.2f;
    public const float PackOhms = 0.0093f;
    public const float CapacityAh = 1.3f;
    public const float TorquePerNewton = 0.014f;
    public const float RotorInertia = 2e-5f;
    public const float MotorLag = 0.03f;
    public const float Interference = 0.95f;

    static readonly float[] ThrottlePts = { 0.5f, 0.6f, 0.7f, 0.8f, 0.9f, 1f };
    static readonly float[] ThrustGrams = { 588f, 803f, 1085f, 1268f, 1507f, 1703f };
    static readonly float[] AmpsAt = { 7.46f, 10.5f, 16.55f, 21.91f, 29.52f, 36.03f };

    public Vector3 Wind;
    public float[] ThrottleCommand = new float[4];
    public Vector3[] MotorLocal = new Vector3[4];
    public int[] Spin = { 1, -1, 1, -1 };

    public float Voltage { get; private set; }
    public float Current { get; private set; }
    public float StateOfCharge { get; private set; } = 1f;
    public float MeanThrottle { get; private set; }
    public bool Grounded { get; private set; }
    public Vector3 Inertia { get; private set; }
    public Vector3 Centre { get; private set; }
    public float MaxHeight { get; private set; }

    Rigidbody body;
    float[] throttle = new float[4];
    float lastCurrent;
    Transform[] fans;
    bool contactLatched;

    public Rigidbody Body => body;

    void Awake()
    {
        // Betaflight's PID runs at a few kilohertz. These default gains
        // are not stable if the loop only runs at 200 Hz.
        Time.fixedDeltaTime = 0.001f;
        Physics.gravity = new Vector3(0f, -Gravity, 0f);
        body = GetComponent<Rigidbody>();
        body.useGravity = true;
        body.mass = MassKg;
        body.linearDamping = 0f;
        body.angularDamping = 0.02f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.maxDepenetrationVelocity = 1.5f;
        PlaceMass();
        fans = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            Transform fan = transform.Find("Fan" + i);
            fans[i] = fan;
        }
        Voltage = OpenCircuit();
    }

    void PlaceMass()
    {
        float arm = 0.14f * Mathf.Sqrt(0.5f);
        MotorLocal[0] = new Vector3(-arm, 0.012f, arm);
        MotorLocal[1] = new Vector3(arm, 0.012f, arm);
        MotorLocal[2] = new Vector3(arm, 0.012f, -arm);
        MotorLocal[3] = new Vector3(-arm, 0.012f, -arm);

        Vector3[] at =
        {
            MotorLocal[0], MotorLocal[1], MotorLocal[2], MotorLocal[3],
            MotorLocal[0] + Vector3.up * 0.016f,
            MotorLocal[1] + Vector3.up * 0.016f,
            MotorLocal[2] + Vector3.up * 0.016f,
            MotorLocal[3] + Vector3.up * 0.016f,
            MotorLocal[0] + Vector3.up * 0.016f,
            MotorLocal[1] + Vector3.up * 0.016f,
            MotorLocal[2] + Vector3.up * 0.016f,
            MotorLocal[3] + Vector3.up * 0.016f,
            MotorLocal[0] * 0.7f + Vector3.up * 0.004f,
            MotorLocal[1] * 0.7f + Vector3.up * 0.004f,
            MotorLocal[2] * 0.7f + Vector3.up * 0.004f,
            MotorLocal[3] * 0.7f + Vector3.up * 0.004f,
            new Vector3(0f, 0.0145f, -0.008f),
            new Vector3(0f, 0.030f, 0f),
            new Vector3(0f, 0.004f, 0f),
            new Vector3(0f, 0.0475f, 0f),
            new Vector3(0f, 0.0142f, 0f),
            new Vector3(0f, -0.035f, 0f),
            new Vector3(0f, -0.02f, 0.045f),
            new Vector3(0f, -0.024f, 0.05f),
            new Vector3(0f, -0.024f, 0.05f),
            new Vector3(0f, 0.01f, 0f),
            new Vector3(-0.0225f, 0.004f, -0.0550f),
            new Vector3(0f, 0.003f, -0.0475f),
        };
        float[] kg =
        {
            0.0305f, 0.0305f, 0.0305f, 0.0305f,
            0.0042f, 0.0042f, 0.0042f, 0.0042f,
            0.0109f, 0.0109f, 0.0109f, 0.0109f,
            0.009375f, 0.009375f, 0.009375f, 0.009375f,
            0.0697f, 0.0081f, 0.0006f, 0.203f, 0.034f, 0.0289f,
            0.0228f, 0.0132f, 0.0059f, 0.050f,
            0.0022f, 0.0069f,
        };

        Vector3 com = Vector3.zero;
        float sum = 0f;
        for (int i = 0; i < kg.Length; i++)
        {
            com += at[i] * kg[i];
            sum += kg[i];
        }
        com /= sum;
        Vector3 inertia = Vector3.zero;
        for (int i = 0; i < kg.Length; i++)
        {
            Vector3 r = at[i] - com;
            inertia.x += kg[i] * (r.y * r.y + r.z * r.z);
            inertia.y += kg[i] * (r.x * r.x + r.z * r.z);
            inertia.z += kg[i] * (r.x * r.x + r.y * r.y);
        }
        inertia += Vector3.one * 0.0004f;
        Inertia = inertia;
        Centre = com;
        body.mass = sum;
        ApplyMass();
    }

    public void ApplyMass()
    {
        body.automaticCenterOfMass = false;
        body.automaticInertiaTensor = false;
        body.centerOfMass = Centre;
        body.inertiaTensor = Inertia;
        body.inertiaTensorRotation = Quaternion.identity;
    }

    public void Step(float dt)
    {
        float blend = 1f - Mathf.Exp(-dt / MotorLag);
        float voltage = Mathf.Max(19.8f, OpenCircuit() - lastCurrent * PackOhms);
        float amps = 0f;
        float throttleSum = 0f;
        float thrustSum = 0f;
        for (int i = 0; i < 4; i++)
        {
            float command = Mathf.Clamp01(ThrottleCommand[i]);
            throttle[i] = Mathf.Lerp(throttle[i], command, blend);
            throttleSum += throttle[i];
            Bench(throttle[i], voltage, out float thrust, out float motorAmps);
            thrust *= GroundEffect(transform.TransformPoint(MotorLocal[i]).y);
            thrustSum += thrust;
            amps += motorAmps;
            Vector3 force = transform.up * thrust;
            body.AddForceAtPosition(force, transform.TransformPoint(MotorLocal[i]), ForceMode.Force);
            body.AddTorque(transform.up * (-Spin[i] * TorquePerNewton * thrust), ForceMode.Force);
            float rpm = throttle[i] * 1750f * voltage * 0.72f;
            float omega = rpm * (Mathf.PI * 2f / 60f);
            Vector3 momentum = transform.up * (Spin[i] * RotorInertia * omega);
            body.AddTorque(Vector3.Cross(body.angularVelocity, momentum), ForceMode.Force);
            if (fans[i] != null)
                fans[i].Rotate(Vector3.up, Spin[i] * rpm * 6f * dt, Space.Self);
        }

        Vector3 air = body.linearVelocity - GustingWind();
        Vector3 airBody = transform.InverseTransformDirection(air);
        Vector3 dragBody = new Vector3(
            -0.5f * AirDensity * 0.010f * airBody.x * Mathf.Abs(airBody.x),
            -0.5f * AirDensity * 0.018f * airBody.y * Mathf.Abs(airBody.y),
            -0.5f * AirDensity * 0.010f * airBody.z * Mathf.Abs(airBody.z));
        body.AddForce(transform.TransformDirection(dragBody), ForceMode.Force);
        // Momentum theory: each rotor's horizontal force is about T * v / v_i,
        // with v_i = sqrt(T / (2 ρ A)). Summed over four rotors that is
        // sqrt(T_total * 8 ρ A) * v, opposing the airspeed.
        Vector3 horizontal = new Vector3(air.x, 0f, air.z);
        float disk = Mathf.PI * PropRadius * PropRadius;
        float gain = Mathf.Sqrt(Mathf.Max(thrustSum, 0f) * 8f * AirDensity * disk);
        body.AddForce(-gain * horizontal, ForceMode.Force);

        lastCurrent = amps;
        Current = amps;
        Voltage = Mathf.Max(19.8f, OpenCircuit() - amps * PackOhms);
        StateOfCharge = Mathf.Clamp01(StateOfCharge - amps * dt / 3600f / CapacityAh);
        MeanThrottle = throttleSum / 4f;
        if (transform.position.y > MaxHeight)
            MaxHeight = transform.position.y;
    }

    public void Cut()
    {
        for (int i = 0; i < 4; i++)
            ThrottleCommand[i] = 0f;
    }

    public void ResetFlight(Vector3 position)
    {
        body.position = position;
        body.rotation = Quaternion.identity;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        StateOfCharge = 1f;
        lastCurrent = 0f;
        Current = 0f;
        Voltage = OpenCircuit();
        MaxHeight = position.y;
        for (int i = 0; i < 4; i++)
        {
            throttle[i] = 0f;
            ThrottleCommand[i] = 0f;
        }
        body.WakeUp();
    }

    public float ThrustAtFull()
    {
        Bench(1f, Voltage, out float thrust, out _);
        return thrust;
    }

    public static void Bench(float throttle, float voltage, out float thrustN, out float amps)
    {
        throttle = Mathf.Clamp01(throttle);
        float grams;
        float amp;
        if (throttle <= 0.5f)
        {
            float scale = throttle / 0.5f;
            grams = 588f * scale * scale;
            amp = 7.46f * scale * scale;
        }
        else
        {
            grams = Sample(throttle, ThrustGrams);
            amp = Sample(throttle, AmpsAt);
        }
        float volt = (voltage / VoltageRef);
        volt *= volt;
        thrustN = grams * 0.00980665f * Interference * volt;
        amps = amp * volt;
    }

    static float Sample(float throttle, float[] values)
    {
        for (int i = 1; i < ThrottlePts.Length; i++)
        {
            if (throttle <= ThrottlePts[i] || i == ThrottlePts.Length - 1)
            {
                float span = ThrottlePts[i] - ThrottlePts[i - 1];
                float t = Mathf.Clamp01((throttle - ThrottlePts[i - 1]) / span);
                return Mathf.Lerp(values[i - 1], values[i], t);
            }
        }
        return values[values.Length - 1];
    }

    static float GroundEffect(float height)
    {
        if (height >= 0.30f || height <= 0.03f)
            return 1f;
        float ratio = PropRadius / (4f * height);
        float denom = 1f - ratio * ratio;
        if (denom < 0.2f)
            return 1.25f;
        return Mathf.Clamp(1f / denom, 1f, 1.25f);
    }

    // Typical LiPo resting voltage, not a curve published for this Tattu pack.
    // The pack still sags by the published 9.3 mΩ on top of this.
    static readonly float[] SocPts = { 0f, 0.10f, 0.20f, 0.40f, 0.60f, 0.80f, 0.90f, 1f };
    static readonly float[] CellVolts = { 3.30f, 3.60f, 3.70f, 3.79f, 3.85f, 3.97f, 4.08f, 4.20f };

    float OpenCircuit()
    {
        float soc = StateOfCharge;
        for (int i = 1; i < SocPts.Length; i++)
        {
            if (soc <= SocPts[i] || i == SocPts.Length - 1)
            {
                float span = SocPts[i] - SocPts[i - 1];
                float t = span <= 0f ? 1f : Mathf.Clamp01((soc - SocPts[i - 1]) / span);
                return 6f * Mathf.Lerp(CellVolts[i - 1], CellVolts[i], t);
            }
        }
        return 25.2f;
    }

    Vector3 GustingWind()
    {
        if (Wind.sqrMagnitude < 0.01f)
            return Vector3.zero;
        float gust = 0.35f * Mathf.Sin(Time.time * 0.8f) + 0.20f * Mathf.Sin(Time.time * 1.7f + 1.2f);
        return Wind + new Vector3(gust, 0f, 0.4f * gust);
    }

    void OnCollisionStay(Collision collision)
    {
        int count = collision.contactCount;
        for (int i = 0; i < count; i++)
        {
            if (collision.GetContact(i).normal.y > 0.45f)
                contactLatched = true;
        }
    }

    void FixedUpdate()
    {
        Grounded = contactLatched;
        contactLatched = false;
    }
}
