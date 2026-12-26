using UnityEngine;

// A red warning light on top of a tall building far away: it fades on and off slowly.
public class Blinker : MonoBehaviour
{
    public Light glow;
    public float period = 2f;
    public float offset;
    Renderer rend;
    float baseIntensity = 1f;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        if (glow != null) baseIntensity = glow.intensity;
    }

    void Update()
    {
        float t = Mathf.Repeat(Time.time / period + offset, 1f);
        float on = t < 0.35f ? Mathf.Sin(t / 0.35f * Mathf.PI) : 0f;
        if (glow != null) glow.intensity = baseIntensity * on;
        if (rend != null) rend.enabled = on > 0.05f;
    }
}
