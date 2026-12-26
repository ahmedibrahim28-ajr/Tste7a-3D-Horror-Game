using UnityEngine;

// Gives a ghost model life: it sways, the arms swing, the hair and cloth drift.
// Put on the "Visual" object. It only moves the children, so Ghost.cs can still move Visual itself.
public class GhostAnim : MonoBehaviour
{
    public float sway = 3f;
    public float armSwing = 10f;

    Transform body, armL, armR, hair;
    float seed;

    void Awake()
    {
        body = transform.Find("Body");
        armL = transform.Find("ArmL");
        armR = transform.Find("ArmR");
        hair = transform.Find("Body/Hair");
        seed = Random.value * 10f;
    }

    void Update()
    {
        float t = Time.time + seed;
        if (body != null)
            body.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * sway * 0.6f, 0, Mathf.Sin(t * 1.7f) * sway);
        if (armL != null) armL.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f) * armSwing, 0, Mathf.Sin(t * 1.1f) * 3f);
        if (armR != null) armR.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f + 2.1f) * armSwing, 0, -Mathf.Sin(t * 1.1f) * 3f);
        if (hair != null) hair.localRotation = Quaternion.Euler(Mathf.Sin(t * 2.2f) * 2f, 0, Mathf.Sin(t * 1.9f) * 3f);
    }
}
