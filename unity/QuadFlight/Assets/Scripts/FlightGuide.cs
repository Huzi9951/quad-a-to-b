using UnityEngine;

/// <summary>
/// Position, then tilt, then rate, then the four motor commands.
/// It reads the rigid body. It does not write its velocity.
/// </summary>
public class FlightGuide : MonoBehaviour
{
    public enum Phase { Takeoff, Transit, Descend, Land, Done }

    public QuadPlant Plant;
    public Vector3 PadB = new Vector3(0f, 0f, 40f);
    public float CruiseHeight = 8f;
    public Phase Stage = Phase.Takeoff;
    public bool Landed { get; private set; }
    public bool HandsOn;
    public Vector3 LastAccel;
    public Vector3 LastAngle;

    float[,] mix = new float[4, 4];
    float[] solved = new float[4];
    float heightIntegral;
    Vector3 horizontalIntegral;
    float groundedFor;
    bool mixingReady;

    void FixedUpdate()
    {
        if (Plant == null || HandsOn)
            return;
        if (!mixingReady)
            BuildMixer();
        if (Landed)
        {
            Plant.Cut();
            Plant.Step(Time.fixedDeltaTime);
            return;
        }

        Vector3 position = transform.position;
        Vector3 velocity = Plant.Body.linearVelocity;
        // A wind landing arrives leaning. Once the skids are down, stop
        // the motors so that lean cannot drive the quad over.
        if (Stage == Phase.Land && Plant.Grounded && Vector3.Dot(transform.up, Vector3.up) > 0.90f)
        {
            Plant.Cut();
            Advance(position, velocity);
            Plant.Step(Time.fixedDeltaTime);
            return;
        }
        Vector3 target = Target(position);
        Vector3 error = target - position;
        float dt = Time.fixedDeltaTime;

        Vector3 horizontalError = new Vector3(error.x, 0f, error.z);
        Vector3 horizontalSpeed = new Vector3(velocity.x, 0f, velocity.z);
        float speedCap = Stage == Phase.Takeoff ? 1.2f : Stage == Phase.Land ? 0.35f : Stage == Phase.Descend ? 1.1f : 2.2f;
        // 2 m/s of wind, with the momentum-theory rotor drag, needs about
        // 16 degrees of lean. That lean has to stay available in the hover
        // and on the way down, or the wind pushes the quad off the pad.
        const float accelCap = 3.4f;
        Vector3 desiredSpeed = Vector3.ClampMagnitude(horizontalError * 0.28f, speedCap);
        const float integralGain = 0.45f;
        Vector3 proposed = (desiredSpeed - horizontalSpeed) * 1.6f + horizontalIntegral * integralGain;
        Vector3 accel = Vector3.ClampMagnitude(proposed, accelCap);
        // Trim builds only while nearly stopped, so the cruise does not
        // store a bias. When the tilt is already at the cap, the extra
        // is taken back out of the integral.
        if (horizontalSpeed.magnitude < 0.9f)
            horizontalIntegral += horizontalError * dt;
        Vector3 excess = proposed - accel;
        if (excess.sqrMagnitude > 1e-8f)
            horizontalIntegral -= excess * (dt / integralGain);
        horizontalIntegral = Vector3.ClampMagnitude(horizontalIntegral, 8f);
        LastAccel = accel;

        float heightError = target.y - position.y;
        heightIntegral = Mathf.Clamp(heightIntegral + heightError * dt, -1.2f, 1.2f);
        float desiredClimb = Mathf.Clamp(heightError * 0.6f, -1.2f, 2.0f);
        float climbAccel = Mathf.Clamp((desiredClimb - velocity.y) * 2.0f + heightIntegral * 0.5f, -1.5f, 2.8f);

        Vector3 specific = new Vector3(accel.x, QuadPlant.Gravity + climbAccel, accel.z);
        float thrust = Plant.Body.mass * specific.magnitude;
        float ceiling = Plant.ThrustAtFull() * 4f * 0.82f;
        if (thrust > ceiling)
            thrust = ceiling;
        if (Vector3.Dot(transform.up, Vector3.up) < 0.2f)
            thrust = Plant.Body.mass * QuadPlant.Gravity * 0.4f;
        Vector3 desiredUp = specific.normalized;

        Vector3 forward = Vector3.ProjectOnPlane(Vector3.forward, desiredUp);
        if (forward.sqrMagnitude < 1e-4f)
            forward = Vector3.ProjectOnPlane(Vector3.forward, desiredUp);
        Quaternion desired = Quaternion.LookRotation(forward.normalized, desiredUp);

        Vector3 angleError = BodyAngle(transform.rotation, desired);
        LastAngle = angleError;
        angleError.y *= 0.45f;
        Vector3 rate = transform.InverseTransformDirection(Plant.Body.angularVelocity);
        Vector3 rateDesired = Vector3.ClampMagnitude(angleError * 3.0f, 1.6f);
        Vector3 moment = Vector3.Scale(Plant.Inertia, (rateDesired - rate) * 12f);
        moment.x = Mathf.Clamp(moment.x, -0.35f, 0.35f);
        moment.y = Mathf.Clamp(moment.y, -0.12f, 0.12f);
        moment.z = Mathf.Clamp(moment.z, -0.35f, 0.35f);

        float[] demand = { thrust, moment.x, moment.y, moment.z };
        if (!Solve(mix, demand, solved))
        {
            float share = thrust / 4f;
            for (int i = 0; i < 4; i++)
                solved[i] = share;
        }

        float limit = Plant.ThrustAtFull();
        for (int i = 0; i < 4; i++)
        {
            float motorThrust = Mathf.Clamp(solved[i], 0f, limit);
            Plant.ThrottleCommand[i] = ThrottleFor(motorThrust, limit);
        }

        Advance(position, velocity);
        Plant.Step(dt);
    }

    /// <summary>
    /// Stick throttle is the radio throttle the bench table is measured against.
    /// bodyRateDesired is radians per second in the body frame: x pitch, y yaw, z roll.
    /// </summary>
    public void CommandMotors(float collectiveThrottle, Vector3 bodyRateDesired)
    {
        if (!mixingReady)
            BuildMixer();
        collectiveThrottle = Mathf.Clamp01(collectiveThrottle);
        QuadPlant.Bench(collectiveThrottle, Plant.Voltage, out float each, out _);
        float thrust = each * 4f;
        Vector3 rate = transform.InverseTransformDirection(Plant.Body.angularVelocity);
        Vector3 moment = Vector3.Scale(Plant.Inertia, (bodyRateDesired - rate) * 12f);
        moment.x = Mathf.Clamp(moment.x, -0.35f, 0.35f);
        moment.y = Mathf.Clamp(moment.y, -0.12f, 0.12f);
        moment.z = Mathf.Clamp(moment.z, -0.35f, 0.35f);
        LastAngle = bodyRateDesired;

        float[] demand = { thrust, moment.x, moment.y, moment.z };
        if (!Solve(mix, demand, solved))
        {
            float share = thrust / 4f;
            for (int i = 0; i < 4; i++)
                solved[i] = share;
        }

        float limit = Plant.ThrustAtFull();
        for (int i = 0; i < 4; i++)
        {
            float motorThrust = Mathf.Clamp(solved[i], 0f, limit);
            Plant.ThrottleCommand[i] = ThrottleFor(motorThrust, limit);
        }
    }

    Vector3 Target(Vector3 position)
    {
        if (Stage == Phase.Takeoff)
            return new Vector3(0f, CruiseHeight, 0f);
        if (Stage == Phase.Transit)
            return new Vector3(PadB.x, CruiseHeight, PadB.z);
        float along = Vector3.Distance(
            new Vector3(position.x, 0f, position.z),
            new Vector3(PadB.x, 0f, PadB.z));
        if (Stage == Phase.Descend)
        {
            float height = along > 2f ? 4f : 0.8f;
            return new Vector3(PadB.x, height, PadB.z);
        }
        // Stay in a low hover until the pad is close. Dropping from
        // several metres out puts the skids on the ground, where the
        // lean cannot slide the quad back onto the mark. A 2 m/s wind
        // only leaves a small net acceleration once the lean that
        // cancels the rotor drag is in place, so the last metre is
        // not a tight hover.
        float landHeight = along > 1.15f ? 0.7f : 0.02f;
        return new Vector3(PadB.x, landHeight, PadB.z);
    }

    void Advance(Vector3 position, Vector3 velocity)
    {
        float along = Vector3.Distance(
            new Vector3(position.x, 0f, position.z),
            new Vector3(PadB.x, 0f, PadB.z));
        if (Stage == Phase.Takeoff && position.y > CruiseHeight - 0.8f && Mathf.Abs(velocity.y) < 0.6f)
            Stage = Phase.Transit;
        else if (Stage == Phase.Transit && along < 6f)
            Stage = Phase.Descend;
        else if (Stage == Phase.Descend && along < 0.9f && position.y < 1.6f)
            Stage = Phase.Land;
        else if (Stage == Phase.Land)
        {
            if (Plant.Grounded && along > 1.6f)
            {
                Stage = Phase.Descend;
                groundedFor = 0f;
            }
            else
            {
                // cos(16°) is about 0.96. That is the lean a 2 m/s wind
                // needs, so the touchdown check has to allow it.
                bool soft = Plant.Grounded
                    && position.y < 0.2f
                    && velocity.y > -0.3f
                    && velocity.y < 0.25f
                    && Vector3.Dot(transform.up, Vector3.up) > 0.93f;
                groundedFor = soft ? groundedFor + Time.fixedDeltaTime : 0f;
                if (groundedFor > 0.45f && along < 1.5f)
                {
                    Landed = true;
                    Stage = Phase.Done;
                }
            }
        }
    }

    static float horizontalSpeed(Vector3 velocity)
    {
        return new Vector3(velocity.x, 0f, velocity.z).magnitude;
    }

    public void ResetMission()
    {
        Stage = Phase.Takeoff;
        Landed = false;
        heightIntegral = 0f;
        horizontalIntegral = Vector3.zero;
        groundedFor = 0f;
    }

    void BuildMixer()
    {
        // Thrust is applied about the centre of mass. The camera sits
        // forward of the motor centre, so a mixer about the origin
        // commands a return tilt that the mass bias cancels.
        Vector3 com = Plant.Centre;
        for (int i = 0; i < 4; i++)
        {
            Vector3 at = Plant.MotorLocal[i] - com;
            mix[0, i] = 1f;
            mix[1, i] = -at.z;
            mix[2, i] = -Plant.Spin[i] * QuadPlant.TorquePerNewton;
            mix[3, i] = at.x;
        }
        mixingReady = true;
    }

    float ThrottleFor(float thrust, float full)
    {
        if (full <= 0.01f)
            return 0f;
        float low = 0f;
        float high = 1f;
        for (int i = 0; i < 14; i++)
        {
            float mid = (low + high) * 0.5f;
            QuadPlant.Bench(mid, Plant.Voltage, out float made, out _);
            if (made < thrust)
                low = mid;
            else
                high = mid;
        }
        return high;
    }

    public static Vector3 BodyAngle(Quaternion current, Quaternion desired)
    {
        Quaternion error = Quaternion.Inverse(current) * desired;
        error.ToAngleAxis(out float degrees, out Vector3 axis);
        if (axis.sqrMagnitude < 1e-8f || float.IsNaN(axis.x))
            return Vector3.zero;
        return axis.normalized * (degrees * Mathf.Deg2Rad);
    }

    static bool Solve(float[,] a, float[] b, float[] x)
    {
        float[,] m = new float[4, 5];
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 4; col++)
                m[row, col] = a[row, col];
            m[row, 4] = b[row];
        }
        for (int col = 0; col < 4; col++)
        {
            int pivot = col;
            float best = Mathf.Abs(m[col, col]);
            for (int row = col + 1; row < 4; row++)
            {
                float value = Mathf.Abs(m[row, col]);
                if (value > best)
                {
                    best = value;
                    pivot = row;
                }
            }
            if (best < 1e-8f)
                return false;
            if (pivot != col)
            {
                for (int k = col; k <= 4; k++)
                {
                    float swap = m[col, k];
                    m[col, k] = m[pivot, k];
                    m[pivot, k] = swap;
                }
            }
            float divisor = m[col, col];
            for (int k = col; k <= 4; k++)
                m[col, k] /= divisor;
            for (int row = 0; row < 4; row++)
            {
                if (row == col)
                    continue;
                float factor = m[row, col];
                for (int k = col; k <= 4; k++)
                    m[row, k] -= factor * m[col, k];
            }
        }
        for (int row = 0; row < 4; row++)
            x[row] = m[row, 4];
        return true;
    }
}
