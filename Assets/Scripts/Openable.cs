using UnityEngine;

// Moves the parts of old furniture (doors, drawers, lids, blankets) like real heavy, worn things.
// Every part is a little spring with friction: it accelerates, swings past a bit, hits a hard stop,
// bounces back a tiny bit and settles. The motion is uneven on purpose (rusty hinges, swollen wood),
// and every hit on a stop makes a sound that depends on how fast it was going.
//   value 0 = closed, value 1 = fully open.
public class Openable : MonoBehaviour
{
    [System.Serializable]
    public class Part
    {
        public Transform t;
        public Vector3 closedPos, openPos;        // local position when closed / open
        public Vector3 closedEuler, openEuler;    // local rotation when closed / open
        public float lag;                         // this part starts a little later than the first one
        public float minX;                        // it can never close more than this (a door that stays ajar)
        public float maxX = 1f;
    }

    public Part[] parts = new Part[0];
    public float stiffness = 38f;       // how hard it is pulled to where it should be
    public float damping = 9f;          // friction: small = swings and bounces, large = slow and heavy
    public float bounce = 0.25f;        // how much it rebounds from a hard stop
    public float creakiness = 0.5f;     // 0 = smooth, 1 = sticks and slips like a rusty hinge
    public string openSound = "hinge";
    public string closeSound = "latch"; // played when it hits the closed stop
    public string stopSound = "";       // played when it hits the fully open stop
    public float volume = 0.6f;
    public float restOpen = 0f;         // how open it is when nobody is using it

    public bool haunted;                // opens a little by itself when you come close, then slams shut
    public float hauntRange = 4f;

    float[] x, v, target, pendAt, pendTarget;
    bool built, wasMoving;
    float chainAt = -1f, chainTarget;
    float seed, boost = 1f, boostUntil;
    int hauntStage;
    float hauntAt;

    void Awake() { Build(); }

    void Build()
    {
        if (built) return;
        built = true;
        seed = Random.value * 20f;
        int n = parts.Length;
        x = new float[n]; v = new float[n]; target = new float[n]; pendAt = new float[n]; pendTarget = new float[n];
        for (int i = 0; i < n; i++)
        {
            x[i] = Mathf.Clamp(restOpen, parts[i].minX, parts[i].maxX);
            target[i] = x[i];
            pendAt[i] = -1f;
        }
        Apply();
    }

    public float Value { get { Build(); return parts.Length > 0 ? x[0] : 0f; } }
    public bool IsOpen { get { Build(); return parts.Length > 0 && target[0] > 0.5f; } }

    // jump to a position at once (used when a floor is reset)
    public void SnapTo(float value)
    {
        Build();
        for (int i = 0; i < parts.Length; i++)
        {
            x[i] = Mathf.Clamp(value, parts[i].minX, parts[i].maxX);
            v[i] = 0; target[i] = x[i]; pendAt[i] = -1f;
        }
        chainAt = -1f; hauntStage = 0; boost = 1f;
        Apply();
    }

    // start moving to a value (0 closed, 1 open), after an optional delay
    public void GoTo(float value, float delay = 0f)
    {
        Build();
        chainAt = -1f;
        for (int i = 0; i < parts.Length; i++)
        {
            pendTarget[i] = value;
            pendAt[i] = Time.time + delay + parts[i].lag;
        }
    }

    // open all the way, wait, then go to another value (hide: the doors open, you step in, they close behind you)
    public void OpenThen(float finalValue, float hold)
    {
        GoTo(1f);
        chainTarget = finalValue;
        chainAt = Time.time + hold;
    }

    void Update()
    {
        Build();
        if (parts.Length == 0) return;
        float dt = Mathf.Min(Time.deltaTime, 0.033f);

        for (int i = 0; i < parts.Length; i++)
            if (pendAt[i] >= 0f && Time.time >= pendAt[i]) BeginMove(i);

        if (chainAt >= 0f && Time.time >= chainAt)
        {
            float t = chainTarget;
            chainAt = -1f;
            GoTo(t);
        }
        if (boost > 1f && Time.time > boostUntil) boost = 1f;

        bool moving = false;
        for (int i = 0; i < parts.Length; i++) if (Step(i, dt)) moving = true;
        if (moving || wasMoving) Apply();
        wasMoving = moving;

        Haunt();
    }

    void BeginMove(int i)
    {
        float t = Mathf.Clamp(pendTarget[i], parts[i].minX, parts[i].maxX);
        pendAt[i] = -1f;
        // the first part makes the "starting to move" sound: a groan as it begins to open or close
        if (i == 0 && Mathf.Abs(t - x[i]) > 0.08f && openSound != "")
            SoundFX.Play3D(openSound, parts[i].t != null ? parts[i].t.position : transform.position, volume * (t > x[i] ? 1f : 0.6f));
        target[i] = t;
        if (Mathf.Abs(t - x[i]) > 0.001f) v[i] += (t > x[i] ? 0.15f : -0.15f);   // a small push to get it moving
    }

    bool Step(int i, float dt)
    {
        Part p = parts[i];
        float tgt = target[i];
        if (Mathf.Abs(tgt - x[i]) < 0.0015f && Mathf.Abs(v[i]) < 0.01f) { x[i] = tgt; v[i] = 0f; return false; }

        // a door that is pushed shut is pushed a little PAST closed, so it slams into its stop at speed
        // (a spring that only aims exactly at the stop would creep up to it without ever hitting it)
        float aim = tgt;
        bool atStop = false;
        if (tgt <= p.minX + 0.001f) { aim = tgt - 0.14f; atStop = x[i] <= p.minX + 0.001f; }
        else if (tgt >= p.maxX - 0.001f) { aim = tgt + 0.14f; atStop = x[i] >= p.maxX - 0.001f; }
        if (atStop && Mathf.Abs(v[i]) < 0.08f) { v[i] = 0f; return false; }

        // rusty hinges: the spring is weaker and stronger from moment to moment
        float noise = Mathf.PerlinNoise(Time.time * 6f + seed, i * 3.7f);
        float k = stiffness * boost * (1f - creakiness * 0.55f * noise);
        float c = damping * Mathf.Sqrt(boost);

        for (int s = 0; s < 2; s++)
        {
            float h = dt * 0.5f;
            float a = k * (aim - x[i]) - c * v[i];
            v[i] += a * h;
            x[i] += v[i] * h;

            if (x[i] < p.minX)
            {
                x[i] = p.minX;
                if (v[i] < 0f)
                {
                    float imp = -v[i];
                    v[i] = imp * bounce;
                    if (imp > 0.3f && p.minX < 0.05f) Impact(i, imp, false);
                }
            }
            else if (x[i] > p.maxX)
            {
                x[i] = p.maxX;
                if (v[i] > 0f)
                {
                    float imp = v[i];
                    v[i] = -imp * bounce * 0.6f;
                    if (imp > 0.6f) Impact(i, imp, true);
                }
            }
        }
        return true;
    }

    void Impact(int i, float speed, bool atOpenEnd)
    {
        string snd = atOpenEnd ? stopSound : closeSound;
        if (snd == "") return;
        Vector3 pos = parts[i].t != null ? parts[i].t.position : transform.position;
        SoundFX.Play3D(snd, pos, volume * Mathf.Clamp(speed * 0.5f, 0.15f, 1f) * (atOpenEnd ? 0.6f : 1f));
    }

    void Apply()
    {
        for (int i = 0; i < parts.Length; i++)
        {
            Part p = parts[i];
            if (p.t == null) continue;
            p.t.localPosition = Vector3.Lerp(p.closedPos, p.openPos, x[i]);
            p.t.localRotation = Quaternion.Euler(Vector3.Lerp(p.closedEuler, p.openEuler, x[i]));
        }
    }

    // spooky: when you come near, it creaks open on its own. If you stay, it slams shut.
    void Haunt()
    {
        if (!haunted) return;
        GameManager gm = GameManager.I;
        if (gm == null || !gm.IsLive) return;
        Vector3 d = gm.player.transform.position - transform.position;
        d.y = 0;
        float dist = d.magnitude;

        if (hauntStage == 0)
        {
            if (dist < hauntRange) { hauntStage = 1; hauntAt = Time.time + Random.Range(1.2f, 3f); }
        }
        else if (hauntStage == 1)
        {
            if (Time.time >= hauntAt)
            {
                GoTo(Random.Range(0.3f, 0.5f));
                hauntStage = 2;
                hauntAt = Time.time + Random.Range(7f, 12f);
            }
        }
        else if (hauntStage == 2)
        {
            if (Time.time >= hauntAt)
            {
                if (dist < 7f && dist > 1.6f)
                {
                    boost = 5f; boostUntil = Time.time + 0.7f;     // slams
                    GoTo(0f);
                    hauntStage = 3;
                }
                else hauntAt = Time.time + 2f;
            }
        }
    }
}
