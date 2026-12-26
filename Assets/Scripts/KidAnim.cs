using UnityEngine;

// Moves a kid's whole body like a real person: hips, torso, head, shoulders, elbows, hips joints, knees and ankles.
// The IntroCutscene only moves the kid and sets a few values (kick, bicycle kick, getting up, looking up...);
// everything else - running, breathing, balance - is worked out here.
public class KidAnim : MonoBehaviour
{
    public Transform model, hips, torso, head;
    public Transform upperArmL, upperArmR, forearmL, forearmR;
    public Transform thighL, thighR, shinL, shinR, footL, footR;

    [System.NonSerialized] public float kick = -1f;      // 0..1 a pass or cross with the right foot (-1 = not kicking)
    [System.NonSerialized] public float bike = -1f;      // 0..1 the bicycle kick, ending on the back (-1 = none)
    [System.NonSerialized] public float getUp = -1f;     // 0..1 getting up from lying on the back (-1 = none)
    [System.NonSerialized] public float lookUp;          // 0 straight ahead .. 1 looking up
    [System.NonSerialized] public float jump;            // metres off the ground (the goalkeeper)
    [System.NonSerialized] public float crouch;          // 0..1 knees bent, ready (goalkeeper)
    [System.NonSerialized] public Vector3 faceTarget;
    [System.NonSerialized] public bool hasFaceTarget;

    // one full body pose, in degrees (and metres for the hip height)
    struct Pose
    {
        public float hy, hipP, hipY, hipR, torP, torY, torR, headP, headY;
        public float thL, thR, thRollL, thRollR, knL, knR, anL, anR;
        public float shPL, shPR, shRL, shRR, elL, elR;

        public static Pose Lerp(Pose a, Pose b, float t)
        {
            Pose p;
            p.hy = Mathf.Lerp(a.hy, b.hy, t); p.hipP = Mathf.Lerp(a.hipP, b.hipP, t); p.hipY = Mathf.Lerp(a.hipY, b.hipY, t); p.hipR = Mathf.Lerp(a.hipR, b.hipR, t);
            p.torP = Mathf.Lerp(a.torP, b.torP, t); p.torY = Mathf.Lerp(a.torY, b.torY, t); p.torR = Mathf.Lerp(a.torR, b.torR, t);
            p.headP = Mathf.Lerp(a.headP, b.headP, t); p.headY = Mathf.Lerp(a.headY, b.headY, t);
            p.thL = Mathf.Lerp(a.thL, b.thL, t); p.thR = Mathf.Lerp(a.thR, b.thR, t); p.thRollL = Mathf.Lerp(a.thRollL, b.thRollL, t); p.thRollR = Mathf.Lerp(a.thRollR, b.thRollR, t);
            p.knL = Mathf.Lerp(a.knL, b.knL, t); p.knR = Mathf.Lerp(a.knR, b.knR, t); p.anL = Mathf.Lerp(a.anL, b.anL, t); p.anR = Mathf.Lerp(a.anR, b.anR, t);
            p.shPL = Mathf.Lerp(a.shPL, b.shPL, t); p.shPR = Mathf.Lerp(a.shPR, b.shPR, t); p.shRL = Mathf.Lerp(a.shRL, b.shRL, t); p.shRR = Mathf.Lerp(a.shRR, b.shRR, t);
            p.elL = Mathf.Lerp(a.elL, b.elL, t); p.elR = Mathf.Lerp(a.elR, b.elR, t);
            return p;
        }
    }

    Vector3 hipsRest, lastPos;
    float speed, phase, yaw, seed;
    bool started;

    void Awake()
    {
        seed = Random.value * 10f;
        if (hips != null) hipsRest = hips.localPosition;
    }

    static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    static float Seg(float u, float a, float b) { return S((u - a) / (b - a)); }

    // relaxed standing: arms hang a little away from the body, knees soft, breathing
    Pose Stand(float t)
    {
        Pose p = new Pose();
        float br = Mathf.Sin(t * 1.7f);
        float shift = Mathf.Sin(t * 0.45f);                // weight moves slowly from foot to foot
        p.hipR = shift * 2f; p.torR = -shift * 1.5f;
        p.torP = br * 0.8f;
        p.thL = -2f; p.thR = -2f; p.knL = 4f + Mathf.Max(0f, shift) * 6f; p.knR = 4f + Mathf.Max(0f, -shift) * 6f;
        p.anL = -p.knL * 0.5f; p.anR = -p.knR * 0.5f;
        p.thRollL = 2f; p.thRollR = 2f;
        p.shRL = 7f + br * 1f; p.shRR = 7f + br * 1f; p.shPL = 3f; p.shPR = 3f;
        p.elL = 12f; p.elR = 12f;
        p.headP = Mathf.Sin(t * 0.7f) * 2f; p.headY = Mathf.Sin(t * 0.37f) * 6f;
        return p;
    }

    // running: thighs swing, knees fold high on the forward swing, the foot pushes off,
    // arms swing against the legs with bent elbows, shoulders twist against the hips, the head stays steady
    Pose Run(Pose p, float run)
    {
        for (int i = 0; i < 2; i++)
        {
            float ph = phase + (i == 0 ? 0f : Mathf.PI);
            float th = -40f * run * Mathf.Sin(ph) - 6f * run;
            float kn = 8f + run * (12f + 78f * Mathf.Max(0f, Mathf.Cos(ph)));
            float push = Mathf.Sin(ph) < -0.6f ? -18f * run : 0f;
            float an = -(th + kn) * 0.45f + push;
            float sh = 34f * run * Mathf.Sin(ph);
            if (i == 0) { p.thL = Mathf.Lerp(p.thL, th, run); p.knL = Mathf.Lerp(p.knL, kn, run); p.anL = Mathf.Lerp(p.anL, an, run); p.shPL = Mathf.Lerp(p.shPL, sh, run); }
            else { p.thR = Mathf.Lerp(p.thR, th, run); p.knR = Mathf.Lerp(p.knR, kn, run); p.anR = Mathf.Lerp(p.anR, an, run); p.shPR = Mathf.Lerp(p.shPR, sh, run); }
        }
        float el = 18f + 72f * run;
        p.elL = Mathf.Lerp(p.elL, el, run); p.elR = Mathf.Lerp(p.elR, el, run);
        p.shRL = Mathf.Lerp(p.shRL, 12f, run); p.shRR = Mathf.Lerp(p.shRR, 12f, run);
        p.torY += 10f * run * Mathf.Sin(phase);
        p.hipY += -6f * run * Mathf.Sin(phase);
        p.hipR += 3f * run * Mathf.Cos(phase);
        p.hipP += 9f * run;
        p.torP += 5f * run;
        p.hy += run * (0.045f * Mathf.Abs(Mathf.Sin(phase)) - 0.035f);
        p.headP -= (p.hipP + p.torP) * 0.8f;                 // keep looking ahead
        p.headY -= p.torY * 0.8f;
        return p;
    }

    void LateUpdate()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 pos = transform.position;
        if (!started) { lastPos = pos; started = true; yaw = transform.eulerAngles.y; }
        Vector3 v = (pos - lastPos) / dt; v.y = 0;
        if (v.magnitude > 20f) v = Vector3.zero;              // a teleport, not a run
        lastPos = pos;
        speed = Mathf.Lerp(speed, v.magnitude, 1f - Mathf.Exp(-8f * dt));
        bool acting = bike >= 0f || getUp >= 0f;

        // turn toward where the kid runs, or toward what it looks at
        float wantYaw = yaw;
        if (v.magnitude > 0.5f && !acting) wantYaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        else if (hasFaceTarget)
        {
            Vector3 d = faceTarget - pos; d.y = 0;
            if (d.sqrMagnitude > 0.01f) wantYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }
        yaw = Mathf.LerpAngle(yaw, wantYaw, 1f - Mathf.Exp((acting ? -3f : -7f) * dt));
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);

        float t = Time.time + seed;
        float run = Mathf.Clamp01(speed / 4.5f);
        if (run > 0.02f) phase += dt * (3.4f + speed * 1.75f);

        Pose p = Stand(t);
        if (run > 0.02f && !acting) p = Run(p, run);

        // ----- goalkeeper: ready, then a jump with both hands up -----
        if (crouch > 0f)
        {
            float c = crouch;
            p.thL -= 40f * c; p.thR -= 40f * c; p.knL += 70f * c; p.knR += 70f * c; p.anL -= 30f * c; p.anR -= 30f * c;
            p.thRollL += 8f * c; p.thRollR += 8f * c;
            p.hy -= 0.14f * c; p.hipP += 22f * c; p.headP -= 18f * c;
            p.shPL -= 35f * c; p.shPR -= 35f * c; p.shRL += 25f * c; p.shRR += 25f * c; p.elL += 30f * c; p.elR += 30f * c;
        }
        if (jump > 0.02f)
        {
            float j = Mathf.Clamp01(jump / 0.5f);
            p.hy += jump;
            p.shPL = Mathf.Lerp(p.shPL, -165f, j); p.shPR = Mathf.Lerp(p.shPR, -165f, j); p.elL = 10f; p.elR = 10f;
            p.shRL = 18f; p.shRR = 18f;
            p.knL += 25f * j; p.knR += 25f * j; p.thL -= 15f * j; p.thR -= 15f * j;
        }

        // ----- a pass / cross with the right foot: plant the left, swing back, strike, follow through -----
        if (kick >= 0f)
        {
            float k = Mathf.Clamp01(kick);
            float back = Seg(k, 0f, 0.42f), strike = Seg(k, 0.42f, 0.62f), follow = Seg(k, 0.62f, 1f);
            Pose q = p;
            q.thL = -12f; q.knL = 22f; q.anL = -8f;
            q.thR = Mathf.Lerp(Mathf.Lerp(0f, 38f, back), -78f, strike);
            q.thR = Mathf.Lerp(q.thR, -35f, follow);
            q.knR = Mathf.Lerp(Mathf.Lerp(10f, 105f, back), 4f, strike);
            q.knR = Mathf.Lerp(q.knR, 18f, follow);
            q.anR = Mathf.Lerp(-10f, -38f, strike);
            q.hipP = Mathf.Lerp(4f, -10f, strike); q.torP = Mathf.Lerp(6f, 2f, strike);
            q.torY = Mathf.Lerp(18f, -22f, strike); q.hipY = Mathf.Lerp(10f, -12f, strike);
            q.shRL = Mathf.Lerp(30f, 65f, strike); q.shPL = -25f; q.elL = 30f;     // left arm out for balance
            q.shRR = 25f; q.shPR = Mathf.Lerp(-10f, 35f, strike); q.elR = 35f;
            q.headP = 18f;                                                           // eyes on the ball
            p = Pose.Lerp(p, q, Mathf.Min(1f, Mathf.Min(k * 6f, (1f - k) * 4f + 0.2f)));
        }

        // ----- the bicycle kick: jump, fall back, scissor the legs, strike over the head, land on the back -----
        if (bike >= 0f)
        {
            float u = Mathf.Clamp01(bike);
            Pose q = new Pose();
            // the body tips over backwards and rises, then comes down flat on the back
            float tip = Seg(u, 0.12f, 0.45f), down = Seg(u, 0.45f, 0.82f);
            q.hipP = Mathf.Lerp(Mathf.Lerp(0f, -78f, tip), -92f, down);
            float rise = Mathf.Sin(Mathf.Clamp01((u - 0.12f) / 0.33f) * Mathf.PI * 0.5f);
            q.hy = Mathf.Lerp(Mathf.Lerp(-0.12f * Seg(u, 0f, 0.12f), 0.5f, rise), -0.64f, down);
            if (u < 0.12f) q.hipP = -6f * Seg(u, 0f, 0.12f);
            // the crouch before the jump
            float pre = Seg(u, 0f, 0.12f) * (1f - tip);
            // left leg swings up first, then the right leg whips over it and strikes
            q.thL = Mathf.Lerp(-30f * pre, -115f, Seg(u, 0.14f, 0.32f));
            q.thL = Mathf.Lerp(q.thL, -35f, Seg(u, 0.38f, 0.55f));
            q.knL = Mathf.Lerp(50f * pre + 20f, 40f, Seg(u, 0.38f, 0.55f));
            q.thR = Mathf.Lerp(-20f * pre, 15f, Seg(u, 0.12f, 0.3f));
            q.thR = Mathf.Lerp(q.thR, -165f, Seg(u, 0.32f, 0.45f));
            q.thR = Mathf.Lerp(q.thR, -55f, Seg(u, 0.5f, 0.8f));
            q.knR = Mathf.Lerp(Mathf.Lerp(50f * pre, 95f, Seg(u, 0.12f, 0.3f)), 2f, Seg(u, 0.32f, 0.45f));
            q.knR = Mathf.Lerp(q.knR, 25f, Seg(u, 0.5f, 0.8f));
            q.anR = Mathf.Lerp(0f, -40f, Seg(u, 0.32f, 0.45f));
            q.anL = -15f;
            // arms out wide for balance, then back to break the fall, then flat on the ground
            q.shRL = Mathf.Lerp(20f, 80f, Seg(u, 0.1f, 0.3f)); q.shRR = q.shRL;
            q.shPL = Mathf.Lerp(Mathf.Lerp(30f * pre, -40f, Seg(u, 0.12f, 0.35f)), -150f, Seg(u, 0.55f, 0.8f)); q.shPR = q.shPL;
            q.elL = 25f; q.elR = 25f;
            // on the ground: legs come down, the head lifts to watch the ball
            float rest = Seg(u, 0.82f, 1f);
            q.thL = Mathf.Lerp(q.thL, 0f, rest); q.thR = Mathf.Lerp(q.thR, -6f, rest);
            q.knL = Mathf.Lerp(q.knL, 20f, rest); q.knR = Mathf.Lerp(q.knR, 10f, rest);
            q.shPL = Mathf.Lerp(q.shPL, -100f, rest); q.shPR = q.shPL;
            q.headP = Mathf.Lerp(10f, 25f, Seg(u, 0.5f, 1f));
            q.torP = Mathf.Lerp(0f, 8f, rest);
            p = q;
        }

        // ----- getting up: roll up to sitting, feet under, push up to standing -----
        if (getUp >= 0f)
        {
            float g = Mathf.Clamp01(getUp);
            Pose lying = new Pose();
            lying.hy = -0.64f; lying.hipP = -92f; lying.thL = 0f; lying.thR = -6f; lying.knL = 20f; lying.knR = 10f;
            lying.shRL = 80f; lying.shRR = 80f; lying.shPL = -100f; lying.shPR = -100f; lying.elL = 25f; lying.elR = 25f; lying.headP = 25f; lying.torP = 8f;
            Pose sit = new Pose();
            sit.hy = -0.6f; sit.hipP = -25f; sit.torP = 25f; sit.thL = -85f; sit.thR = -70f; sit.knL = 110f; sit.knR = 95f; sit.anL = -20f; sit.anR = -20f;
            sit.shPL = 20f; sit.shPR = 20f; sit.shRL = 25f; sit.shRR = 25f; sit.elL = 10f; sit.elR = 10f; sit.headP = 5f;
            Pose squat = new Pose();
            squat.hy = -0.36f; squat.hipP = 35f; squat.torP = 10f; squat.thL = -95f; squat.thR = -95f; squat.knL = 125f; squat.knR = 125f; squat.anL = -30f; squat.anR = -30f;
            squat.shPL = -30f; squat.shPR = -30f; squat.shRL = 15f; squat.shRR = 15f; squat.elL = 20f; squat.elR = 20f; squat.headP = -30f;
            Pose stand = Stand(t);
            if (g < 0.35f) p = Pose.Lerp(lying, sit, S(g / 0.35f));
            else if (g < 0.65f) p = Pose.Lerp(sit, squat, S((g - 0.35f) / 0.3f));
            else p = Pose.Lerp(squat, stand, S((g - 0.65f) / 0.35f));
        }

        p.headP -= lookUp * 38f;
        p.torP -= lookUp * 6f;
        Apply(p);
    }

    void Apply(Pose p)
    {
        if (hips != null)
        {
            hips.localPosition = hipsRest + new Vector3(0f, p.hy, 0f);
            hips.localRotation = Quaternion.Euler(p.hipP, p.hipY, p.hipR);
        }
        if (torso != null) torso.localRotation = Quaternion.Euler(p.torP, p.torY, p.torR);
        if (head != null) head.localRotation = Quaternion.Euler(p.headP, p.headY, 0f);
        if (upperArmL != null) upperArmL.localRotation = Quaternion.Euler(p.shPL, 0f, -p.shRL);
        if (upperArmR != null) upperArmR.localRotation = Quaternion.Euler(p.shPR, 0f, p.shRR);
        if (forearmL != null) forearmL.localRotation = Quaternion.Euler(-p.elL, 0f, 0f);
        if (forearmR != null) forearmR.localRotation = Quaternion.Euler(-p.elR, 0f, 0f);
        if (thighL != null) thighL.localRotation = Quaternion.Euler(p.thL, 0f, -p.thRollL);
        if (thighR != null) thighR.localRotation = Quaternion.Euler(p.thR, 0f, p.thRollR);
        if (shinL != null) shinL.localRotation = Quaternion.Euler(p.knL, 0f, 0f);
        if (shinR != null) shinR.localRotation = Quaternion.Euler(p.knR, 0f, 0f);
        if (footL != null) footL.localRotation = Quaternion.Euler(p.anL, 0f, 0f);
        if (footR != null) footR.localRotation = Quaternion.Euler(p.anR, 0f, 0f);
    }
}
