using UnityEngine;

// A faint golden twinkle on the drawer or bed where your lost key landed.
// You only notice it when you are fairly close, and it ticks softly now and then.
public class KeyGlint : MonoBehaviour
{
    public float baseIntensity = 0.55f;
    Light glow;
    float seed, tickTimer;

    void Awake()
    {
        glow = GetComponent<Light>();
        seed = Random.value * 10f;
        tickTimer = Random.Range(2f, 5f);
    }

    void Update()
    {
        float t = Time.time + seed;
        float twinkle = 0.55f + 0.45f * Mathf.Sin(t * 3.1f) * Mathf.Sin(t * 1.7f + 1f);
        if (glow != null) glow.intensity = baseIntensity * Mathf.Max(0.15f, twinkle);

        GameManager gm = GameManager.I;
        if (gm == null || !gm.IsLive) return;
        Vector3 d = gm.player.transform.position - transform.position; d.y = 0;
        if (d.magnitude > 6f) return;
        tickTimer -= Time.deltaTime;
        if (tickTimer <= 0f)
        {
            tickTimer = Random.Range(4f, 7f);
            SoundFX.Play3D("tick", transform.position, 0.35f);
        }
    }
}
