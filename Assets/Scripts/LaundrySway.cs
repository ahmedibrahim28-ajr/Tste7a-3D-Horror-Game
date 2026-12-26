using UnityEngine;

// Laundry that blows in the wind. It swings with the gusts, gets pushed aside when you walk
// through it, and snaps loudly when a strong gust hits.
public class LaundrySway : MonoBehaviour
{
    public float phase;
    public float strength = 1f;
    float lastFlap = -10f;

    void Update()
    {
        float t = Time.time;
        float gust = Mathf.PerlinNoise(t * 0.22f, 0.37f) * 2f - 1f;                       // wind shared by everything
        float own = Mathf.Sin(t * 1.6f + phase) * 0.35f + (Mathf.PerlinNoise(t * 0.8f + phase, 5f) - 0.5f);
        float angle = (gust * 9f + own * 5f) * strength;
        float twist = Mathf.Sin(t * 1.1f + phase) * 3f * strength;

        GameManager gm = GameManager.I;
        if (gm != null && gm.player != null)
        {
            Vector3 d = gm.player.transform.position - transform.position;
            d.y = 0;
            float dist = d.magnitude;
            if (dist < 1.1f)
            {
                float side = Mathf.Sign(Vector3.Dot(d, transform.right));
                angle += -side * 14f * (1f - dist / 1.1f);
            }
            if (gm.IsLive && dist < 14f && Mathf.Abs(gust) > 0.72f && t - lastFlap > 5f)
            {
                lastFlap = t + Random.Range(0f, 2f);
                SoundFX.Play3D("flap", transform.position, 0.5f);
            }
        }
        transform.localRotation = Quaternion.Euler(0, twist, angle);
    }
}
