using UnityEngine;

// The lens of the flashlight in your hand glows when the beam is on.
public class FlashlightModel : MonoBehaviour
{
    public Light beam;
    public Renderer lens;
    Material lensMat;

    void Start()
    {
        if (lens != null)
        {
            lensMat = lens.material;
            lensMat.EnableKeyword("_EMISSION");
        }
    }

    void Update()
    {
        if (lensMat == null || beam == null) return;
        float k = beam.enabled ? Mathf.Clamp01(beam.intensity / 3f) : 0f;
        lensMat.SetColor("_EmissionColor", new Color(1f, 0.93f, 0.7f) * (k * 2.5f));
    }
}
