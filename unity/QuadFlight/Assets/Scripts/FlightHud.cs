using UnityEngine;

public class FlightHud : MonoBehaviour
{
    public QuadPlant Plant;
    public FlightGuide Guide;
    public StickPilot Pilot;

    GUIStyle label;
    Texture2D panel;

    void OnGUI()
    {
        if (Plant == null || Guide == null)
            return;
        if (label == null)
        {
            panel = new Texture2D(1, 1);
            panel.SetPixel(0, 0, new Color(0.05f, 0.06f, 0.08f, 0.92f));
            panel.Apply();
            label = new GUIStyle(GUI.skin.label);
            label.fontSize = 18;
            label.normal.textColor = new Color(0.96f, 0.97f, 0.94f);
            label.wordWrap = true;
            label.padding = new RectOffset(16, 16, 14, 14);
            label.alignment = TextAnchor.UpperLeft;
        }

        float speed = new Vector3(Plant.Body.linearVelocity.x, 0f, Plant.Body.linearVelocity.z).magnitude;
        string text;
        if (Pilot != null && Pilot.HandsOn)
        {
            string mode = Pilot.AngleMode ? "Angle" : "Acro";
            string arm = Pilot.Armed ? "Armed" : "Disarmed";
            text =
                arm + "   " + mode +
                "\n" + Pilot.Notice +
                "\n\nHeight " + transform.position.y.ToString("0.00") + " m" +
                "    Speed " + speed.ToString("0.0") + " m/s" +
                "\nThrottle " + (Pilot.Throttle * 100f).ToString("0") + "%" +
                "    Pack " + Plant.Voltage.ToString("0.0") + " V" +
                "\n\nHold S until the throttle is 0, then press Space." +
                "\nW lifts the throttle. About 28% hovers." +
                "\nArrow keys tilt. A and D turn. R back to the pad.";
        }
        else
        {
            Vector3 toPad = Guide.PadB - transform.position;
            toPad.y = 0f;
            text =
                "Phase " + Guide.Stage +
                "\nHeight " + transform.position.y.ToString("0.00") + " m" +
                "    Speed " + speed.ToString("0.0") + " m/s" +
                "\nTo pad B " + toPad.magnitude.ToString("0.0") + " m" +
                "\nThrottle " + (Plant.MeanThrottle * 100f).ToString("0") + "%" +
                "    Pack " + Plant.Voltage.ToString("0.0") + " V";
        }

        float width = Mathf.Clamp(Screen.width * 0.46f, 320f, 520f);
        float inner = width - label.padding.left - label.padding.right;
        float height = label.CalcHeight(new GUIContent(text), inner);
        float x = (Screen.width - width) * 0.5f;
        float y = Mathf.Max(16f, Screen.height * 0.05f);
        if (y + height > Screen.height - 16f)
            y = Mathf.Max(8f, Screen.height - height - 16f);
        var rect = new Rect(x, y, width, height);
        GUI.DrawTexture(rect, panel);
        GUI.Label(rect, text, label);
    }
}

public class ChaseCam : MonoBehaviour
{
    public Transform Target;

    void LateUpdate()
    {
        if (Target == null)
            return;
        Vector3 focus = Target.position + Vector3.up * 0.4f;
        Vector3 behind = focus - Target.forward * 4.5f + Vector3.up * 2.2f;
        transform.position = Vector3.Lerp(transform.position, behind, 1f - Mathf.Exp(-4f * Time.deltaTime));
        transform.LookAt(focus + Target.forward * 2f);
    }
}
