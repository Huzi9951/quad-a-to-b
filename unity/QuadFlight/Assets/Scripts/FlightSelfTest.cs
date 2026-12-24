using System.IO;
using UnityEngine;

/// <summary>
/// Batch exit. The only place a velocity is written is ResetFlight,
/// which puts the quad back on the pad between the two logged flights.
/// </summary>
public class FlightSelfTest : MonoBehaviour
{
    public static bool Finished;
    public static bool Passed;

    public QuadPlant Plant;
    public FlightGuide Guide;
    public Vector3 StartPosition;

    int flight;
    float startedAt;
    float resetAt;
    bool waiting;
    bool shot;
    bool firstOk;
    bool secondOk;
    string firstLine = "wind flight not finished";
    string secondLine = "still-air flight not finished";

    void Start()
    {
        if (!Application.isBatchMode || StickFlightTest.Driving)
        {
            enabled = false;
            return;
        }
        Plant.Wind = new Vector3(2f, 0f, 0f);
        startedAt = Time.time;
    }

    void Update()
    {
        if (Finished || Plant == null)
            return;
        if (!shot && flight == 0 && transform.position.y > 4f && transform.position.z > 8f)
        {
            shot = true;
            Camera cam = Camera.main;
            if (cam != null)
                SaveShot(cam, @"D:\Reusable-Booster\unity\flight-shot.png");
        }
        if (waiting)
        {
            if (Time.time < resetAt)
                return;
            waiting = false;
            Plant.Wind = Vector3.zero;
            Plant.ResetFlight(StartPosition);
            Guide.ResetMission();
            flight = 1;
            startedAt = Time.time;
            return;
        }

        bool timedOut = Time.time - startedAt > 75f;
        bool fell = transform.position.y < -1f || transform.position.y > 30f;
        if (!Guide.Landed && !timedOut && !fell)
            return;

        bool ok = Judge();
        string line = Report(ok, timedOut, fell);
        if (flight == 0)
        {
            firstOk = ok;
            firstLine = "wind 2 m/s  " + line;
            waiting = true;
            resetAt = Time.time + 0.4f;
            return;
        }
        secondOk = ok;
        secondLine = "still air   " + line;
        Passed = firstOk && secondOk;
        File.WriteAllText(
            @"D:\Reusable-Booster\unity\quad-flight-result.txt",
            firstLine + "\n" + secondLine + "\n" + (Passed ? "PASS" : "FAIL") + "\n");
        Finished = true;
    }

    bool Judge()
    {
        Vector3 flat = transform.position - Guide.PadB;
        flat.y = 0f;
        return Guide.Landed
            && Plant.MaxHeight > 3f
            && flat.magnitude < 1.5f
            && Vector3.Dot(transform.up, Vector3.up) > 0.92f
            && Plant.StateOfCharge > 0.5f;
    }

    string Report(bool ok, bool timedOut, bool fell)
    {
        Vector3 flat = transform.position - Guide.PadB;
        flat.y = 0f;
        return "ok=" + ok
            + " landed=" + Guide.Landed
            + " phase=" + Guide.Stage
            + " pos=" + transform.position.ToString("0.0")
            + " vel=" + Plant.Body.linearVelocity.ToString("0.0")
            + " acc=" + Guide.LastAccel.ToString("0.00")
            + " ang=" + Guide.LastAngle.ToString("0.00")
            + " dist=" + flat.magnitude.ToString("0.00")
            + " up=" + Vector3.Dot(transform.up, Vector3.up).ToString("0.00")
            + " maxH=" + Plant.MaxHeight.ToString("0.00")
            + " soc=" + Plant.StateOfCharge.ToString("0.00")
            + " throttle=" + Plant.MeanThrottle.ToString("0.00")
            + " V=" + Plant.Voltage.ToString("0.00")
            + " I=" + Plant.Body.inertiaTensor.ToString("0.000")
            + (timedOut ? " TIMEOUT" : "")
            + (fell ? " FELL" : "");
    }

    static void SaveShot(Camera cam, string path)
    {
        var rt = new RenderTexture(1280, 720, 24);
        RenderTexture previous = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        cam.targetTexture = previous;
        RenderTexture.active = null;
        Destroy(tex);
        Destroy(rt);
    }
}
