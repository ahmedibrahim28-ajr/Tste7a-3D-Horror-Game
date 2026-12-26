using UnityEngine;

// A haunted rocking chair. It starts to rock by itself when you come near,
// creaks with every swing, and the doll turns its head to follow you.
// When you get really close it suddenly stops.
public class RockingChair : MonoBehaviour
{
    public Transform rocker;     // the part that rocks
    public Transform dollHead;   // the doll's head

    float amp, phase, lastSign = 1f;

    void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null || !gm.IsLive || rocker == null) return;

        Vector3 to = gm.player.transform.position - transform.position;
        to.y = 0;
        float dist = to.magnitude;
        if (dist > 40f) return;      // chairs on other floors are far away

        float target = (dist < 9f && dist > 2.8f && !gm.player.hidden) ? 1f : 0f;
        amp = Mathf.MoveTowards(amp, target, Time.deltaTime * (target > amp ? 0.4f : 1.5f));

        phase += Time.deltaTime * 2.1f;
        float s = Mathf.Sin(phase);
        rocker.localRotation = Quaternion.Euler(s * 9f * amp, 0, 0);

        // a creak each time it changes direction
        float sign = s >= 0 ? 1f : -1f;
        if (sign != lastSign)
        {
            lastSign = sign;
            if (amp > 0.35f) SoundFX.Play3D("creak", transform.position, 0.45f * amp);
        }

        // the doll slowly looks at you
        if (dollHead != null && dist < 9f && !gm.player.hidden && to.sqrMagnitude > 0.01f)
        {
            Quaternion want = Quaternion.LookRotation(to.normalized, Vector3.up);
            dollHead.rotation = Quaternion.Slerp(dollHead.rotation, want, Time.deltaTime * 0.9f);
        }
    }
}
