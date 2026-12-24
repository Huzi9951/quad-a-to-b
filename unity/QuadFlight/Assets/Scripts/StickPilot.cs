using UnityEngine;

/// <summary>
/// Mode 2 radio into a Betaflight-style angle and acro controller.
/// The numbers are the ones typed on the SpeedyBee rates page.
/// Sticks never write the rigid-body velocity. They set throttle and a rate,
/// and the motors come from the same bench table as the automatic flight.
/// </summary>
public class StickPilot : MonoBehaviour
{
    // Configurator values. CLI on Betaflight 4.x stores the hundredths:
    // roll_rc_rate 80, roll_srate 60, roll_expo 20, and the same for pitch.
    // Yaw is 70, 50, 10. Angle limit 55 degrees.
    public const float RollRcRate = 0.80f;
    public const float RollSuper = 0.60f;
    public const float RollExpo = 0.20f;
    public const float YawRcRate = 0.70f;
    public const float YawSuper = 0.50f;
    public const float YawExpo = 0.10f;
    public const float AngleLimitDeg = 55f;

    public QuadPlant Plant;
    public FlightGuide Guide;
    public Vector3 Home;

    public bool HandsOn;
    public bool Scripted;
    public bool Armed;
    public bool AngleMode = true;
    public float Throttle;
    public float Roll;
    public float Pitch;
    public float Yaw;
    public string Notice = "Disarmed. Throttle down, then Space to arm.";

    public float PitchDegrees { get; private set; }
    public float RollDegrees { get; private set; }

    // Betaflight 4.5 defaults from pid.h: roll 45/80/40/120, pitch 47/84/46/125, yaw 45/80/0/120.
    const float PScale = 0.032029f;
    const float IScale = 0.244381f;
    const float DScale = 0.000529f;
    const float FScale = 0.013754f;

    float iPitch;
    float iRoll;
    float iYaw;
    float prevPitchGyro;
    float prevRollGyro;
    float prevYawGyro;
    float dPitch;
    float dRoll;
    float dYaw;
    float pitchCommand;
    float rollCommand;
    bool gyroReady;
    float gesture;
    bool spaceWas;
    bool modeWas;
    bool windWas;

    void Awake()
    {
        HandsOn = !Application.isBatchMode || StickFlightTest.Driving;
        Scripted = StickFlightTest.Driving;
        if (Guide != null)
            Guide.HandsOn = HandsOn;
    }

    void FixedUpdate()
    {
        if (!HandsOn || Plant == null || Guide == null)
            return;
        float dt = Time.fixedDeltaTime;
        if (!Scripted)
            ReadRadio(dt);

        if (!Armed)
        {
            iPitch = iRoll = iYaw = 0f;
            pitchCommand = rollCommand = 0f;
            gyroReady = false;
            Plant.Cut();
            Plant.Step(dt);
            return;
        }

        MixMotors(Mathf.Max(Throttle, 0.045f), dt);
        Plant.Step(dt);
    }

    void MixMotors(float collective, float dt)
    {
        Vector3 down = transform.InverseTransformDirection(Vector3.down);
        PitchDegrees = Mathf.Atan2(down.z, -down.y) * Mathf.Rad2Deg;
        RollDegrees = Mathf.Atan2(-down.x, -down.y) * Mathf.Rad2Deg;

        float pitchSetpoint;
        float rollSetpoint;
        float yawSetpoint = BetaflightDegreesPerSecond(Yaw, YawRcRate, YawExpo, YawSuper);
        if (!AngleMode)
        {
            pitchSetpoint = BetaflightDegreesPerSecond(Pitch, RollRcRate, RollExpo, RollSuper);
            rollSetpoint = BetaflightDegreesPerSecond(Roll, RollRcRate, RollExpo, RollSuper);
        }
        else
        {
            // Level P is 50. Betaflight turns that into 5 deg/s of rate per degree of tilt error.
            float tilt = Mathf.Min(new Vector2(Roll, Pitch).magnitude, 1f) * AngleLimitDeg * Mathf.Deg2Rad;
            Vector3 desiredUp = Vector3.up;
            if (tilt > 1e-4f)
            {
                Vector2 direction = new Vector2(Roll, Pitch).normalized;
                desiredUp = new Vector3(direction.x * Mathf.Sin(tilt), Mathf.Cos(tilt), direction.y * Mathf.Sin(tilt));
            }
            Vector3 nose = Vector3.ProjectOnPlane(Vector3.forward, desiredUp);
            if (nose.sqrMagnitude < 1e-4f)
                nose = Vector3.forward;
            Vector3 error = FlightGuide.BodyAngle(transform.rotation, Quaternion.LookRotation(nose.normalized, desiredUp));
            pitchSetpoint = Mathf.Clamp(error.x * Mathf.Rad2Deg * 5f, -90f, 90f);
            rollSetpoint = Mathf.Clamp(-error.z * Mathf.Rad2Deg * 5f, -90f, 90f);
            float follow = 1f - Mathf.Exp(-dt / 0.08f);
            pitchCommand += (pitchSetpoint - pitchCommand) * follow;
            rollCommand += (rollSetpoint - rollCommand) * follow;
            pitchSetpoint = pitchCommand;
            rollSetpoint = rollCommand;
        }

        Vector3 body = transform.InverseTransformDirection(Plant.Body.angularVelocity) * Mathf.Rad2Deg;
        float pitchGyro = body.x;
        float rollGyro = -body.z;
        float yawGyro = body.y;
        float pitchPid = AxisPid(pitchSetpoint, pitchGyro, ref iPitch, ref prevPitchGyro, ref dPitch, 47f, 84f, 46f, 125f, 500f, AngleMode, dt);
        float rollPid = AxisPid(rollSetpoint, rollGyro, ref iRoll, ref prevRollGyro, ref dRoll, 45f, 80f, 40f, 120f, 500f, AngleMode, dt);
        float yawPid = AxisPid(yawSetpoint, yawGyro, ref iYaw, ref prevYawGyro, ref dYaw, 45f, 80f, 0f, 120f, 400f, false, dt);
        gyroReady = true;

        float pitch = pitchPid / 1000f;
        float roll = rollPid / 1000f;
        float yaw = yawPid / 1000f;
        Plant.ThrottleCommand[0] = Mathf.Clamp01(collective - pitch + roll - yaw);
        Plant.ThrottleCommand[1] = Mathf.Clamp01(collective - pitch - roll + yaw);
        Plant.ThrottleCommand[2] = Mathf.Clamp01(collective + pitch - roll - yaw);
        Plant.ThrottleCommand[3] = Mathf.Clamp01(collective + pitch + roll + yaw);
    }

    float AxisPid(float setpoint, float gyro, ref float iTerm, ref float previous, ref float filteredD, float p, float i, float d, float f, float limit, bool angleAxis, float dt)
    {
        float error = setpoint - gyro;
        float pTerm = p * PScale * error;
        if (Mathf.Abs(setpoint) < 40f)
            iTerm = Mathf.Clamp(iTerm + i * IScale * error * dt, -400f, 400f);
        if (gyroReady && dt > 1e-5f)
        {
            float raw = d * DScale * (-(gyro - previous) / dt);
            float follow = 1f - Mathf.Exp(-dt * 628f);
            filteredD += (raw - filteredD) * follow;
        }
        else
        {
            filteredD = 0f;
        }
        previous = gyro;
        float fTerm = angleAxis ? 0f : f * FScale * setpoint;
        return Mathf.Clamp(pTerm + iTerm + filteredD + fTerm, -limit, limit);
    }

    void ReadRadio(float dt)
    {
        float pitchTarget = KeyAxis(KeyCode.UpArrow, KeyCode.DownArrow);
        float rollTarget = KeyAxis(KeyCode.RightArrow, KeyCode.LeftArrow);
        float yawTarget = KeyAxis(KeyCode.D, KeyCode.A);
        pitchTarget = Combine(pitchTarget, Axis("RadioPitch"));
        rollTarget = Combine(rollTarget, Axis("RadioRoll"));
        yawTarget = Combine(yawTarget, Axis("RadioYaw"));

        float follow = 1f - Mathf.Exp(-12f * dt);
        Pitch = Mathf.Lerp(Pitch, pitchTarget, follow);
        Roll = Mathf.Lerp(Roll, rollTarget, follow);
        Yaw = Mathf.Lerp(Yaw, yawTarget, follow);

        float throttleRate = 0f;
        if (Input.GetKey(KeyCode.W))
            throttleRate += 1f;
        if (Input.GetKey(KeyCode.S))
            throttleRate -= 1f;
        throttleRate += Axis("RadioThrottle");
        Throttle = Mathf.Clamp01(Throttle + throttleRate * 0.40f * dt);

        bool space = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.JoystickButton0);
        if (space && !spaceWas)
            ToggleArm();
        spaceWas = space;

        bool mode = Input.GetKey(KeyCode.M) || Input.GetKey(KeyCode.JoystickButton1);
        if (mode && !modeWas)
        {
            AngleMode = !AngleMode;
            Notice = AngleMode
                ? "Angle mode. The stick sets the tilt, up to 55 degrees, and the quad levels when you let go."
                : "Acro. The stick sets the rotation rate. Full stick is 400 deg/s on pitch and roll.";
        }
        modeWas = mode;

        bool wind = Input.GetKey(KeyCode.N);
        if (wind && !windWas)
        {
            bool on = Plant.Wind.sqrMagnitude < 0.1f;
            Plant.Wind = on ? new Vector3(2f, 0f, 0f) : Vector3.zero;
            Notice = on ? "Crosswind 2 m/s from the side. The sticks are not told the wind." : "Wind off.";
        }
        windWas = wind;

        if (Input.GetKey(KeyCode.R))
        {
            Armed = false;
            Throttle = 0f;
            Pitch = 0f;
            Roll = 0f;
            Yaw = 0f;
            Plant.ResetFlight(Home);
            Guide.ResetMission();
            Notice = "Back on the pad, disarmed.";
        }

        if (!Armed && Throttle < 0.05f && Yaw > 0.9f)
        {
            gesture += dt;
            if (gesture > 0.35f)
            {
                Armed = true;
                gesture = 0f;
                Notice = "Armed with the stick. Throttle down and yaw left to disarm.";
            }
        }
        else if (Armed && Throttle < 0.15f && Yaw < -0.9f)
        {
            gesture += dt;
            if (gesture > 0.35f)
            {
                Armed = false;
                gesture = 0f;
                Notice = "Disarmed.";
            }
        }
        else
        {
            gesture = 0f;
        }
    }

    void ToggleArm()
    {
        if (Armed)
        {
            Armed = false;
            Notice = "Disarmed.";
            return;
        }
        if (Throttle > 0.08f)
        {
            Notice = "Throttle down before arming. A high throttle will not arm.";
            return;
        }
        Armed = true;
        Notice = AngleMode
            ? "Armed, angle mode. Hover is about 28% throttle. The quad will not hold height for you."
            : "Armed, acro. Hover is about 28% throttle.";
    }

    static float KeyAxis(KeyCode positive, KeyCode negative)
    {
        float value = 0f;
        if (Input.GetKey(positive))
            value += 1f;
        if (Input.GetKey(negative))
            value -= 1f;
        return value;
    }

    static float Combine(float keyboard, float pad)
    {
        return Mathf.Clamp(keyboard + pad, -1f, 1f);
    }

    static float Axis(string name)
    {
        float value = Input.GetAxisRaw(name);
        if (Mathf.Abs(value) < 0.04f)
            return 0f;
        return Mathf.Clamp(value, -1f, 1f);
    }

    /// <summary>
    /// Betaflight rate curve. Stick is -1 to 1. Super rate uses the raw stick,
    /// expo shapes the command, and the result is degrees per second.
    /// </summary>
    public static float BetaflightDegreesPerSecond(float stick, float rcRate, float expo, float superRate)
    {
        stick = Mathf.Clamp(stick, -1f, 1f);
        float abs = Mathf.Abs(stick);
        float shaped = stick * abs * abs * expo + stick * (1f - expo);
        float rate = 200f * rcRate * shaped;
        float denom = Mathf.Clamp(1f - abs * superRate, 0.01f, 1f);
        return rate / denom;
    }
}
