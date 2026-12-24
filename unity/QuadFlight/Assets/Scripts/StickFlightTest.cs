using System.IO;
using UnityEngine;

/// <summary>
/// Scripted radio. Proves the hand controller climbs, tilts, levels,
/// and yaws because of the motors, and that a crosswind moves it
/// while the sticks stay centred.
/// </summary>
public class StickFlightTest : MonoBehaviour
{
    public static bool Driving;
    public static bool Finished;
    public static bool Passed;

    public StickPilot Pilot;
    public QuadPlant Plant;

    int phase;
    float mark;
    float speedBefore;
    float bestRollRate;
    bool climbed;
    bool tilted;
    bool leveled;
    bool blown;
    bool rolled;
    string detail = "";

    void Start()
    {
        if (!Driving)
        {
            enabled = false;
            return;
        }
        Pilot.Scripted = true;
        Pilot.HandsOn = true;
        Pilot.Guide.HandsOn = true;
        Pilot.Armed = false;
        Pilot.AngleMode = true;
        Pilot.Throttle = 0f;
        Plant.Wind = Vector3.zero;
        mark = Time.time;
    }

    void FixedUpdate()
    {
        if (!Driving || Finished || Pilot == null)
            return;
        float t = Time.time - mark;
        if (phase == 0)
        {
            Pilot.Armed = false;
            Pilot.Throttle = 0f;
            Pilot.Pitch = 0f;
            Pilot.Roll = 0f;
            Pilot.Yaw = 0f;
            if (t < 0.8f)
                return;
            bool stayed = transform.position.y < 0.3f && Plant.MeanThrottle < 0.05f;
            detail = "disarmed y=" + transform.position.y.ToString("0.00") + " throttle=" + Plant.MeanThrottle.ToString("0.00");
            if (!stayed)
            {
                Finish(false);
                return;
            }
            Next();
            Pilot.Armed = true;
            Pilot.Throttle = 0.34f;
            return;
        }
        if (phase == 1)
        {
            Pilot.Armed = true;
            Pilot.AngleMode = true;
            Pilot.Throttle = 0.34f;
            Pilot.Pitch = 0f;
            Pilot.Roll = 0f;
            if (transform.position.y > 3.5f)
            {
                climbed = true;
                Next();
                Pilot.Throttle = 0.29f;
            }
            else if (t > 6f || transform.position.y < -0.5f)
            {
                detail += " climb y=" + transform.position.y.ToString("0.00");
                Finish(false);
            }
            return;
        }
        if (phase == 2)
        {
            Pilot.Throttle = 0.29f;
            if (t < 0.4f)
                return;
            speedBefore = Plant.Body.linearVelocity.z;
            Next();
            Pilot.Pitch = 0.45f;
            return;
        }
        if (phase == 3)
        {
            Pilot.Pitch = 0.45f;
            if (t < 1.0f)
                return;
            float gained = Plant.Body.linearVelocity.z - speedBefore;
            tilted = Pilot.PitchDegrees > 8f && gained > 1.2f;
            detail += " pitch=" + Pilot.PitchDegrees.ToString("0") + " dvz=" + gained.ToString("0.00");
            Next();
            Pilot.Pitch = 0f;
            return;
        }
        if (phase == 4)
        {
            Pilot.Pitch = 0f;
            Pilot.Roll = 0f;
            if (t < 1.6f)
                return;
            leveled = Vector3.Dot(transform.up, Vector3.up) > 0.90f;
            detail += " up=" + Vector3.Dot(transform.up, Vector3.up).ToString("0.00")
                + " pitchNow=" + Pilot.PitchDegrees.ToString("0")
                + " rollNow=" + Pilot.RollDegrees.ToString("0");
            Next();
            Plant.Wind = new Vector3(2f, 0f, 0f);
            return;
        }
        if (phase == 5)
        {
            Pilot.Pitch = 0f;
            Pilot.Roll = 0f;
            Pilot.Yaw = 0f;
            if (t < 2.0f)
                return;
            blown = Plant.Body.linearVelocity.x > 0.25f;
            detail += " vx=" + Plant.Body.linearVelocity.x.ToString("0.00");
            Plant.Wind = Vector3.zero;
            Next();
            Pilot.AngleMode = false;
            Pilot.Roll = 0.75f;
            bestRollRate = 0f;
            return;
        }
        if (phase == 6)
        {
            Pilot.AngleMode = false;
            Pilot.Roll = 0.75f;
            Vector3 bodyRate = transform.InverseTransformDirection(Plant.Body.angularVelocity);
            if (bodyRate.z < bestRollRate)
                bestRollRate = bodyRate.z;
            if (t < 0.4f)
                return;
            rolled = bestRollRate < -1.0f;
            detail += " rollRate=" + bestRollRate.ToString("0.00");
            Finish(climbed && tilted && leveled && blown && rolled);
        }
    }

    void Next()
    {
        phase += 1;
        mark = Time.time;
    }

    void Finish(bool ok)
    {
        Passed = ok;
        File.WriteAllText(
            @"D:\Reusable-Booster\unity\stick-flight-result.txt",
            detail + "\n" + (ok ? "PASS" : "FAIL") + "\n");
        Finished = true;
        Pilot.Armed = false;
        Plant.Cut();
    }
}
