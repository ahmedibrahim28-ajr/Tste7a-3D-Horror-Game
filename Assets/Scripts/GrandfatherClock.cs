using UnityEngine;

// A grandfather clock that ticks in the dark. The pendulum swings, and when you get
// very close the ticking suddenly stops.
public class GrandfatherClock : MonoBehaviour
{
    public Transform pendulum;
    float timer;

    void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null || !gm.IsLive) return;

        Vector3 d = gm.player.transform.position - transform.position;
        d.y = 0;
        float dist = d.magnitude;
        if (dist > 40f) return;

        if (pendulum != null) pendulum.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * Mathf.PI) * 12f);

        timer -= Time.deltaTime;
        if (timer <= 0)
        {
            timer = 1f;
            if (dist < 11f && dist > 2.2f) SoundFX.Play3D("tick", transform.position, 0.45f);
        }
    }
}
