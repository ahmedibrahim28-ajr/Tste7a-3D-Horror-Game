using UnityEngine;

// A chandelier that groans, sways, loses a chain link, and then falls when you walk under it.
// It falls with real gravity, tumbles a little, bounces, rocks on its arms and goes quiet.
// The crash is loud and wakes up the ghosts. If it lands on you, you die.
public class FallingObject : MonoBehaviour
{
    public float triggerDistance = 2.6f;   // how close you must be to set it off
    public float warningTime = 1.8f;       // seconds between the first creak and the fall
    public float groundY = 0.78f;          // height of this object when its ring rests on the floor
    public float gravity = 11f;            // a little stronger than real gravity so it feels snappy

    enum S { Armed, Warning, Falling, Settling, Fallen }
    S st = S.Armed;

    float timer, vy;
    Vector3 startPos;
    Quaternion startRot;
    LevelInfo level;

    // sway / tumble
    Vector3 swayAxis, spinAxis, drift;
    float swayPhase, swayDeg;
    float sag;                  // how far the chandelier has slipped down on its chain
    bool snapped1, snapped2;
    float spinDeg, spinSpeed;   // tumble while falling
    int impacts;
    Quaternion releaseRot;

    // settling on the floor
    float settleT, impactTilt, restTilt;
    float[] tinkleAt = new float[5];
    int tinkleIdx;

    // candle lights and flames
    Light[] lights;
    float[] lightBase;
    Transform flames;

    void Awake()
    {
        startPos = transform.position;
        startRot = transform.rotation;
        level = GetComponentInParent<LevelInfo>();
        lights = GetComponentsInChildren<Light>(true);
        lightBase = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++) lightBase[i] = lights[i].intensity;
        flames = transform.Find("Flames");
    }

    public void ResetObject()
    {
        st = S.Armed;
        transform.position = startPos;
        transform.rotation = startRot;
        sag = 0; impacts = 0; snapped1 = snapped2 = false;
        SetLights(1f);
        if (flames != null) flames.gameObject.SetActive(true);
    }

    float Flat(Vector3 p)
    {
        Vector3 d = p - transform.position;
        d.y = 0;
        return d.magnitude;
    }

    void SetLights(float k)
    {
        for (int i = 0; i < lights.Length; i++)
        {
            lights[i].enabled = k > 0.01f;
            lights[i].intensity = lightBase[i] * k;
        }
    }

    // candles flutter more and more as the chain gets ready to give way
    float Flicker(float strength)
    {
        float n = Mathf.PerlinNoise(Time.time * 13f, 4.2f);
        return Mathf.Clamp01(1f - strength * (1f - n) * 1.2f);
    }

    void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null || !gm.IsLive || gm.current != level) return;

        Vector3 pp = gm.player.transform.position;
        bool hidden = gm.player.hidden;
        float dt = Time.deltaTime;

        switch (st)
        {
            // ------------------------------------------------------------------
            case S.Armed:
                if (!hidden && Flat(pp) < triggerDistance)
                {
                    st = S.Warning;
                    timer = warningTime;
                    float a = Random.value * Mathf.PI * 2f;
                    swayAxis = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    swayPhase = 0;
                    SoundFX.Play3D("creak", transform.position, 0.8f);
                }
                break;

            // ------------------------------------------------------------------
            // The old chain groans and the chandelier starts to swing. One link breaks
            // and it drops a few centimetres with a jolt, then the last link lets go.
            case S.Warning:
            {
                timer -= dt;
                float k = 1f - Mathf.Clamp01(timer / warningTime);          // 0 -> 1

                swayPhase += dt * (2.2f + 1.2f * k);                         // a pendulum swings faster as it is kicked
                swayDeg = Mathf.Sin(swayPhase) * (0.5f + 3.2f * k * k);
                float tremble = (Mathf.PerlinNoise(Time.time * 20f, 1.7f) - 0.5f) * 1.4f * k;

                if (!snapped1 && k > 0.55f)
                {
                    snapped1 = true;
                    SoundFX.Play3D("snap", transform.position + Vector3.up * 0.3f, 0.7f);
                    sag = 0.06f;                                              // a sudden slip
                    swayDeg += 2.5f;
                }
                sag = Mathf.Lerp(sag, sag > 0 ? 0.035f : 0f, 1f - Mathf.Exp(-6f * dt));   // settles into a small sag
                if (!snapped2 && k > 0.88f)
                {
                    snapped2 = true;
                    SoundFX.Play3D("creak", transform.position, 0.55f);
                }

                transform.position = startPos + Vector3.down * sag;
                transform.rotation = Quaternion.AngleAxis(swayDeg + tremble, swayAxis) * startRot;
                SetLights(Flicker(0.2f + 0.7f * k));

                if (timer <= 0)
                {
                    st = S.Falling;
                    vy = -0.4f;                                               // it starts moving gently, then speeds up
                    releaseRot = transform.rotation;
                    // keeps the sideways speed it had when the chain let go
                    float side = Mathf.Cos(swayPhase) * (0.5f + 3.2f * k * k) * Mathf.Deg2Rad * 2.2f * 1.5f;
                    drift = Vector3.Cross(Vector3.up, swayAxis) * side;
                    float b = Random.value * Mathf.PI * 2f;
                    spinAxis = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b));
                    spinSpeed = Random.Range(24f, 40f) * (Random.value > 0.5f ? 1f : -1f);
                    spinDeg = 0; impacts = 0;
                    SoundFX.Play3D("snap", transform.position + Vector3.up * 0.3f, 0.9f);
                }
                break;
            }

            // ------------------------------------------------------------------
            case S.Falling:
            {
                vy -= gravity * dt;
                Vector3 pos = transform.position;
                pos.y += vy * dt;
                pos += drift * dt;
                drift *= (1f - 0.8f * dt);

                spinDeg += spinSpeed * dt;
                transform.rotation = Quaternion.AngleAxis(spinDeg, spinAxis) * releaseRot;
                SetLights(Flicker(0.6f));

                // it hits the player
                if (!hidden && Flat(pp) < 1.1f && pos.y < 2.2f)
                {
                    transform.position = pos;
                    st = S.Fallen;
                    SoundFX.Play3D("crash", pos, 0.9f);
                    KillFlames();
                    gm.PlayerDied("A chandelier fell on you!");
                    break;
                }

                // it hits the floor
                if (pos.y <= groundY)
                {
                    pos.y = groundY;
                    if (impacts == 0)
                    {
                        SoundFX.Play3D("crash", pos, 0.9f);
                        gm.AlertGhosts();
                        KillFlames();
                        impactTilt = spinDeg;
                    }
                    else
                    {
                        SoundFX.Play3D("glass", pos, 0.5f);
                    }
                    impacts++;
                    vy = -vy * 0.2f;                                          // a small bounce
                    drift *= 0.3f;
                    spinSpeed *= 0.35f;
                    if (Mathf.Abs(vy) < 0.7f)
                    {
                        vy = 0;
                        BeginSettling();
                    }
                }
                transform.position = pos;
                break;
            }

            // ------------------------------------------------------------------
            // it rocks back and forth on its arms until it comes to rest
            case S.Settling:
            {
                settleT += dt;
                float damp = Mathf.Exp(-2.6f * settleT);
                float ang = restTilt + (impactTilt - restTilt) * damp * Mathf.Cos(settleT * 9f);
                transform.rotation = Quaternion.AngleAxis(ang, spinAxis) * releaseRot;
                transform.position = new Vector3(transform.position.x, groundY, transform.position.z);

                // pieces of crystal keep falling off and tinkling for a while
                while (tinkleIdx < tinkleAt.Length && settleT >= tinkleAt[tinkleIdx])
                {
                    Vector3 off = new Vector3(Random.Range(-0.5f, 0.5f), -0.5f, Random.Range(-0.5f, 0.5f));
                    SoundFX.Play3D("glass", transform.position + off, Random.Range(0.25f, 0.45f));
                    tinkleIdx++;
                }

                // the last candle light dies
                float glow = Mathf.Clamp01(1f - settleT / 1.4f);
                SetLights(glow * 0.35f * Flicker(0.9f));

                if (settleT > 2.6f)
                {
                    st = S.Fallen;
                    SetLights(0f);
                    transform.rotation = Quaternion.AngleAxis(restTilt, spinAxis) * releaseRot;
                }
                break;
            }
        }
    }

    void BeginSettling()
    {
        st = S.Settling;
        settleT = 0;
        tinkleIdx = 0;
        // the tilt it started rocking from, and the smaller tilt it will rest at
        impactTilt = Mathf.Clamp(spinDeg, -28f, 28f);
        restTilt = Mathf.Sign(impactTilt == 0 ? 1f : impactTilt) * Mathf.Min(Mathf.Abs(impactTilt), 11f) * 0.8f;
        float t = 0.15f;
        for (int i = 0; i < tinkleAt.Length; i++) { t += Random.Range(0.12f, 0.5f); tinkleAt[i] = t; }
    }

    void KillFlames()
    {
        if (flames != null) flames.gameObject.SetActive(false);   // candles go out when it hits
    }
}
