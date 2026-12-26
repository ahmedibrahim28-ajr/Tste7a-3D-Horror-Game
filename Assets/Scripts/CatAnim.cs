using UnityEngine;

// Keeps the cat alive and cute: it breathes, blinks, tilts its head, looks at you,
// waves its curly tail, and walks with its little legs when the CatGuide moves it.
public class CatAnim : MonoBehaviour
{
    public Transform model;              // everything that is drawn
    public Transform head;               // turns and tilts around the neck
    public Transform eyes;               // squashed flat for a moment to blink
    public Transform tail;               // sways around its root
    public Transform[] legs = new Transform[0];   // hip pivots: front left, front right, back left, back right
    public bool turnToPlayer = true;     // the whole body turns a little toward you (the hungry cat downstairs)

    [System.NonSerialized] public float walk;    // 0 standing still, 1 walking (set by CatGuide)
    [System.NonSerialized] public float happy;   // 0..1: tail up and waving

    float yaw, headYaw, tilt, tiltTarget, tiltTimer, seed, phase, blinkTimer, blinkT = 1f;
    Vector3 modelPos;
    Quaternion tailRest = Quaternion.identity, headRest = Quaternion.identity;
    Quaternion[] legRest = new Quaternion[0];

    void Awake()
    {
        seed = Random.value * 10f;
        if (model != null) modelPos = model.localPosition;
        if (tail != null) tailRest = tail.localRotation;
        if (head != null) headRest = head.localRotation;
        legRest = new Quaternion[legs.Length];
        for (int i = 0; i < legs.Length; i++) legRest[i] = legs[i] != null ? legs[i].localRotation : Quaternion.identity;
        blinkTimer = Random.Range(1f, 4f);
        tiltTimer = Random.Range(2f, 5f);
    }

    // angle (degrees) from the cat's nose (-X) to a direction given in the space of 'space'
    static float AngleTo(Transform space, Vector3 worldDir)
    {
        Vector3 local = space.InverseTransformDirection(worldDir);
        return Mathf.Atan2(local.z, -local.x) * Mathf.Rad2Deg;
    }

    void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null || !gm.IsLive || model == null) return;

        Vector3 to = gm.player.transform.position - transform.position;
        to.y = 0;
        float dist = to.magnitude;
        if (dist > 16f) return;                                   // nobody sees it from here

        float t = Time.time + seed;
        float dt = Time.deltaTime;
        float near = Mathf.Clamp01(1f - dist / 6f);               // 0 far away, 1 right next to you

        // the whole body turns toward you a little (never so much that it turns into a wall)
        float bodyTarget = 0f;
        if (turnToPlayer && dist > 0.1f) bodyTarget = Mathf.Clamp(AngleTo(transform, to.normalized), -55f, 55f);
        yaw = Mathf.LerpAngle(yaw, bodyTarget, 1f - Mathf.Exp(-3f * dt));
        model.localRotation = Quaternion.Euler(0f, yaw, 0f);

        // walking: diagonal legs swing together, the body bobs a little
        if (walk > 0.01f) phase += dt * 10f;
        float swing = Mathf.Sin(phase) * 30f * walk;
        for (int i = 0; i < legs.Length; i++)
        {
            if (legs[i] == null) continue;
            float s = (i == 0 || i == 3) ? swing : -swing;          // front-left + back-right, then front-right + back-left
            legs[i].localRotation = legRest[i] * Quaternion.Euler(0f, 0f, s);
        }
        float bob = walk * Mathf.Abs(Mathf.Sin(phase)) * 0.014f;

        // soft breathing
        float breath = 1f + 0.018f * Mathf.Sin(t * 3.2f) * (1f - walk);
        model.localScale = new Vector3(1f, breath, 1f);
        model.localPosition = modelPos + new Vector3(0f, bob, 0f);

        // the head looks at you when you are close, and every few seconds it tilts curiously
        if (head != null)
        {
            float hTarget = 0f;
            if (dist < 7f && dist > 0.1f) hTarget = Mathf.Clamp(AngleTo(model, to.normalized), -50f, 50f);
            headYaw = Mathf.LerpAngle(headYaw, hTarget, 1f - Mathf.Exp(-5f * dt));
            tiltTimer -= dt;
            if (tiltTimer <= 0f)
            {
                tiltTimer = Random.Range(2.5f, 6f);
                tiltTarget = (Random.value < 0.6f && walk < 0.5f) ? (Random.value < 0.5f ? -16f : 16f) : 0f;
            }
            tilt = Mathf.Lerp(tilt, tiltTarget, 1f - Mathf.Exp(-4f * dt));
            float nod = walk * Mathf.Sin(phase * 2f) * 2.5f;
            head.localRotation = headRest * Quaternion.Euler(tilt, headYaw, nod);
        }

        // blink
        if (eyes != null)
        {
            blinkTimer -= dt;
            if (blinkTimer <= 0f) { blinkT = 0f; blinkTimer = Random.Range(2f, 5f); }
            blinkT = Mathf.Min(1f, blinkT + dt * 7f);
            float close = 1f - Mathf.Abs(blinkT * 2f - 1f);          // 0 -> 1 -> 0
            eyes.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.1f, close), 1f);
        }

        // a curly tail that waves gently, faster and higher when it is happy or you are close
        if (tail != null)
        {
            float joy = Mathf.Clamp01(Mathf.Max(happy, near * 0.7f));
            float sp = 1.6f + 2.2f * joy;
            float side = Mathf.Sin(t * sp) * (8f + 10f * joy);
            float lift = -6f * joy + Mathf.Sin(t * sp * 0.5f) * 3f;
            tail.localRotation = tailRest * Quaternion.Euler(side, 0f, lift);
        }
    }
}
