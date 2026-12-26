using UnityEngine;

// The opening scene: a street football final at sunset. The captain crosses to Bassel (orange hair,
// Ronaldo 7 shirt), who tries a bicycle kick - and sends the ball over the goal onto the roof of the Hale house.
// The streetlights come on, and the friends make it the captain's problem.
// Everything is played from one timeline (about 42 seconds). Positions are in the street's own space.
public class IntroCutscene : MonoBehaviour
{
    public KidAnim[] kids = new KidAnim[0];      // 0 captain (you), 1 Marco, 2 Sami, 3 Bassel, 4 defender, 5 goalkeeper
    public Transform ball;
    public float ballRadius = 0.11f;
    public Renderer[] lampHeads = new Renderer[0];
    public Light[] lampLights = new Light[0];
    public Material lampOn, lampOff;
    public Renderer haleWindow;
    public Material haleWindowOn, haleWindowOff;
    public Light haleWindowLight;
    public Light sun;
    public Vector3 roofLand = new Vector3(28.5f, 9.64f, 0.8f);    // where the ball first hits the roof
    public Vector3 roofRest = new Vector3(30.4f, 9.64f, 1.8f);    // where it rolls to a stop
    public Vector3 haleWindowPos = new Vector3(24f, 6.9f, -2.6f);

    public const float Length = 42.5f;

    [System.NonSerialized] public float t;       // story time
    [System.NonSerialized] public bool done;
    float sunBase = 1f;
    Color ambientStart = new Color(0.36f, 0.3f, 0.31f), ambientEnd = new Color(0.12f, 0.11f, 0.16f);
    AudioSource crickets;
    bool[] fired = new bool[32];
    bool[] lampLit;
    float smoothLook = -999f;
    Renderer[] captainParts;                     // hidden while we look through the captain's own eyes
    bool captainHidden;
    Vector3 lookS;

    // ------------------------------------------------------------------ paths (time, x, z)
    static readonly float[][] pCaptain = {
        new float[]{0,1,0}, new float[]{3,3,0.5f}, new float[]{6,6,1.2f}, new float[]{8.5f,9.3f,0.4f}, new float[]{9.1f,9.9f,0.6f},
        new float[]{11,11.4f,2.3f}, new float[]{12.5f,12.2f,3f}, new float[]{13.1f,12.4f,3f}, new float[]{42.5f,12.4f,3f} };
    static readonly float[][] pMarco = {
        new float[]{0,-3,2.2f}, new float[]{6.5f,4,2}, new float[]{8,6.5f,2.2f}, new float[]{11,10,1f}, new float[]{14,12.4f,0.9f},
        new float[]{16,12.9f,1f}, new float[]{32.4f,12.9f,1.1f}, new float[]{33.1f,11.6f,1.8f}, new float[]{34f,11.5f,3.8f}, new float[]{42.5f,11.5f,3.8f} };
    static readonly float[][] pSami = {
        new float[]{0,-1,-2.5f}, new float[]{7.1f,6,-2}, new float[]{8.5f,8,-2}, new float[]{11,10.5f,-1.4f}, new float[]{14,12.6f,-1f},
        new float[]{20,12.9f,-0.8f}, new float[]{32.4f,12.9f,-0.8f}, new float[]{34f,11.5f,2.2f}, new float[]{42.5f,11.5f,2.2f} };
    static readonly float[][] pBassel = {
        new float[]{0,8,-1}, new float[]{5,10,-0.5f}, new float[]{8,13,0.5f}, new float[]{10.2f,14.8f,0.3f}, new float[]{11.5f,15f,0.2f},
        new float[]{23f,15f,0.2f}, new float[]{32.4f,14.6f,0.5f}, new float[]{34.6f,11.2f,3f}, new float[]{42.5f,11.2f,3f} };
    static readonly float[][] pDefender = {
        new float[]{0,-1,3.5f}, new float[]{6.5f,3,2.8f}, new float[]{8.5f,7,1.5f}, new float[]{11,14.2f,-0.9f}, new float[]{13.8f,14.6f,-0.8f},
        new float[]{16,14.6f,-0.7f}, new float[]{42.5f,14.6f,-0.7f} };
    static readonly float[][] pKeeper = {
        new float[]{0,16.6f,-0.6f}, new float[]{3,16.6f,0.6f}, new float[]{6,16.6f,-0.4f}, new float[]{9,16.6f,0.3f}, new float[]{12,16.6f,0},
        new float[]{16,16.6f,0.15f}, new float[]{42.5f,16.6f,0.15f} };
    static readonly float[][][] paths = { pCaptain, pMarco, pSami, pBassel, pDefender, pKeeper };

    // the key moments
    const float crossAt = 12.75f;          // the captain crosses
    const float bikeStart = 13.95f, bikeLen = 1.78f;
    const float contactAt = 14.75f;        // Bassel's foot meets the ball (bicycle kick at 45%)
    const float landAt = 17.75f;           // the ball hits the roof
    const float getUpStart = 21f, getUpLen = 1.8f;
    static readonly Vector3 contactOffset = new Vector3(0.6f, 1.6f, 0f);    // from Bassel's feet: above and behind him

    struct Line { public float a, b; public string s; public Line(float a, float b, string s) { this.a = a; this.b = b; this.s = s; } }
    static readonly Line[] lines = {
        new Line(0.6f, 5.2f, "Last day of summer. The final of the Street Cup."),
        new Line(5.8f, 8.3f, "Tied. Ninety seconds left."),
        new Line(8.5f, 10.4f, "MARCO:  Captain! Down the wing!"),
        new Line(10.6f, 12.6f, "BASSEL:  Captain! Cross it! Watch this, Ronaldo style!"),
        new Line(20.6f, 22.6f, "BASSEL:  ...Did everyone see that?!"),
        new Line(22.8f, 25.8f, "SAMI:  ...That's the Hale house."),
        new Line(26.6f, 30.4f, "Every kid knows the rule: never go near the Hale house after the streetlights come on."),
        new Line(33.0f, 35.6f, "MARCO:  Your ball, Captain. Your problem."),
        new Line(35.8f, 38.8f, "BASSEL:  I'd come with you... but I think my mom is calling me."),
        new Line(39.0f, 41.3f, "SAMI:  We'll wait at the gate. Probably.")
    };

    // ------------------------------------------------------------------ public
    public void Begin()
    {
        gameObject.SetActive(true);
        t = 0f;
        done = false;
        fired = new bool[32];
        smoothLook = -999f;
        lampLit = new bool[lampHeads.Length];
        for (int i = 0; i < lampHeads.Length; i++) SetLamp(i, false);
        if (haleWindow != null) haleWindow.sharedMaterial = haleWindowOff;
        if (haleWindowLight != null) haleWindowLight.enabled = false;
        if (sun != null) { sun.gameObject.SetActive(true); sunBase = 1.15f; }
        if (crickets == null)
        {
            crickets = gameObject.AddComponent<AudioSource>();
            crickets.clip = SoundFX.Get("crickets");
            crickets.loop = true;
            crickets.spatialBlend = 0f;
        }
        crickets.volume = 0.22f * SoundFX.Master;
        crickets.Play();
        Evaluate(0f);
    }

    public void Finish()
    {
        done = true;
        ShowCaptain(true);
        if (crickets != null) crickets.Stop();
        if (sun != null) sun.gameObject.SetActive(false);
    }

    public string Subtitle(out float alpha)
    {
        alpha = 0f;
        foreach (Line l in lines)
            if (t >= l.a && t <= l.b)
            {
                alpha = Mathf.Clamp01(Mathf.Min((t - l.a) / 0.3f, (l.b - t) / 0.3f));
                return l.s;
            }
        return "";
    }

    // black at the very start and the very end
    public float Fade { get { return Mathf.Max(Mathf.Clamp01(1f - t / 0.8f), Mathf.Clamp01((t - (Length - 1.3f)) / 1.1f)); } }

    void Update()
    {
        if (done) return;
        // slow motion on the shot
        float rate = (t > 14.1f && t < 15.4f) ? 0.3f : 1f;
        t += Time.deltaTime * rate;
        if (t >= Length) { t = Length; Finish(); }
        Evaluate(t);
    }

    // ------------------------------------------------------------------ the timeline
    Vector3 L(Vector3 p) { return transform.TransformPoint(p); }

    static Vector3 PathAt(float[][] k, float time)
    {
        if (time <= k[0][0]) return new Vector3(k[0][1], 0, k[0][2]);
        for (int i = 1; i < k.Length; i++)
            if (time <= k[i][0])
            {
                float u = (time - k[i - 1][0]) / Mathf.Max(0.001f, k[i][0] - k[i - 1][0]);
                u = u * u * (3f - 2f * u) * 0.35f + u * 0.65f;       // a little ease, but kids keep running
                return new Vector3(Mathf.Lerp(k[i - 1][1], k[i][1], u), 0, Mathf.Lerp(k[i - 1][2], k[i][2], u));
            }
        float[] e = k[k.Length - 1];
        return new Vector3(e[1], 0, e[2]);
    }

    Vector3 KidPos(int i, float time) { return PathAt(paths[i], time); }

    // the spot just in front of a kid's feet
    Vector3 Foot(int i, float time)
    {
        Vector3 a = KidPos(i, time), b = KidPos(i, time + 0.15f);
        Vector3 dir = b - a;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector3.right;
        return a + dir.normalized * 0.38f + new Vector3(0, ballRadius, 0);
    }

    Vector3 Contact() { return KidPos(3, contactAt) + contactOffset; }

    Vector3 BallAt(float time)
    {
        if (time < 6.5f) return Foot(1, time) + Vector3.right * 0.12f * Mathf.Abs(Mathf.Sin(time * 6f));
        if (time < 7.1f) return Pass(Foot(1, 6.5f), Foot(2, 7.1f), (time - 6.5f) / 0.6f, 0.15f);
        if (time < 8.5f) return Foot(2, time) + Vector3.right * 0.12f * Mathf.Abs(Mathf.Sin(time * 6f));
        if (time < 9.1f) return Pass(Foot(2, 8.5f), Foot(0, 9.1f), (time - 8.5f) / 0.6f, 0.2f);
        if (time < crossAt) return Foot(0, time) + Vector3.right * 0.14f * Mathf.Abs(Mathf.Sin(time * 6.5f));
        // the cross: a high ball from the wing to Bassel
        if (time < contactAt) return Pass(Foot(0, crossAt), Contact(), (time - crossAt) / (contactAt - crossAt), 3f);
        // the bicycle kick: high over the goal, over the fence, onto the roof
        Vector3 land = roofLand + new Vector3(0, ballRadius, 0);
        if (time < landAt) return Pass(Contact(), land, (time - contactAt) / (landAt - contactAt), 5f);
        Vector3 b2 = land + new Vector3(0.8f, 0, 0.3f), b3 = b2 + new Vector3(0.5f, 0, 0.25f);
        Vector3 rest = roofRest + new Vector3(0, ballRadius, 0);
        if (time < landAt + 0.6f) return Pass(land, b2, (time - landAt) / 0.6f, 0.55f);
        if (time < landAt + 1.0f) return Pass(b2, b3, (time - landAt - 0.6f) / 0.4f, 0.2f);
        if (time < landAt + 2.2f) { float u = (time - landAt - 1.0f) / 1.2f; u = 1f - (1f - u) * (1f - u); return Vector3.Lerp(b3, rest, u); }
        return rest;
    }

    static Vector3 Pass(Vector3 a, Vector3 b, float s, float hop)
    {
        s = Mathf.Clamp01(s);
        Vector3 p = Vector3.Lerp(a, b, s);
        p.y += 4f * hop * s * (1f - s);
        return p;
    }

    void Evaluate(float time)
    {
        GameManager gm = GameManager.I;

        // ----- kids -----
        Vector3 roofLook = L(new Vector3(28f, 9f, 0.5f));
        for (int i = 0; i < kids.Length && i < paths.Length; i++)
        {
            KidAnim k = kids[i];
            if (k == null) continue;
            k.transform.position = L(KidPos(i, time));
            k.kick = -1f; k.bike = -1f; k.getUp = -1f; k.jump = 0f; k.crouch = 0f; k.lookUp = 0f;
            k.hasFaceTarget = true;
            k.faceTarget = ball != null ? ball.position : roofLook;
            if (time > contactAt && time < 20.5f) k.lookUp = Mathf.Clamp01((ball.position.y - 1f) / 6f);
            else if (time >= 20.5f && time < 26f) { k.faceTarget = roofLook; k.lookUp = 1f; }
            else if (time >= 26f && time < 32.4f) { k.faceTarget = roofLook; k.lookUp = 0.55f; }
        }
        if (kids.Length > 5)
        {
            KidAnim cap = kids[0], bas = kids[3], keep = kids[5];
            // Bassel calls for it, facing the captain, then turns his back to the goal for the bicycle kick
            if (time > 10.4f && time < 12.9f) bas.faceTarget = cap.transform.position;
            if (time >= 13.4f && time < getUpStart + getUpLen) bas.faceTarget = bas.transform.position + transform.TransformDirection(Vector3.left);
            if (time >= bikeStart && time < getUpStart) bas.bike = Mathf.Clamp01((time - bikeStart) / bikeLen);
            if (time >= bikeStart + bikeLen && time < getUpStart) bas.lookUp = 0f;
            if (time >= getUpStart && time < getUpStart + getUpLen) bas.getUp = (time - getUpStart) / getUpLen;
            // the captain's cross (strike at about 55% of the kick)
            if (time > crossAt - 0.42f && time < crossAt + 0.35f) cap.kick = (time - (crossAt - 0.42f)) / 0.77f;
            // the goalkeeper gets ready, then jumps far too late
            if (time > 11f && time < 14.8f) keep.crouch = 1f;
            if (time > 14.8f && time < 15.8f) keep.jump = Mathf.Sin((time - 14.8f) / 1f * Mathf.PI) * 0.5f;
            // at the end the friends gather round the captain
            if (time > 32.4f)
            {
                Vector3 c = cap.transform.position;
                for (int i = 1; i < 5; i++) { kids[i].faceTarget = c; kids[i].lookUp = 0f; }
                cap.faceTarget = kids[3].transform.position; cap.lookUp = 0f;
            }
        }

        // ----- ball -----
        if (ball != null)
        {
            Vector3 before = ball.position;
            ball.position = L(BallAt(time));
            Vector3 mv = ball.position - before;
            if (mv.sqrMagnitude > 0.000001f && mv.magnitude < 3f)
            {
                Vector3 axis = Vector3.Cross(Vector3.up, mv.normalized);
                ball.rotation = Quaternion.AngleAxis(mv.magnitude / ballRadius * Mathf.Rad2Deg, axis) * ball.rotation;
            }
        }

        // ----- sounds -----
        Cue(0, 6.5f, () => SoundFX.Play3D("shout", kids[1].transform.position, 0.6f));
        Cue(1, 8.6f, () => SoundFX.Play3D("shout", kids[1].transform.position, 0.8f));
        Cue(2, 10.7f, () => SoundFX.Play3D("shout", kids[3].transform.position, 0.9f));
        Cue(3, crossAt, () => { if (gm != null) SoundFX.Play2D(gm.sfx, "kick", 0.7f); });
        Cue(4, contactAt, () => { if (gm != null) SoundFX.Play2D(gm.sfx, "kick", 1f); });
        Cue(5, bikeStart + bikeLen * 0.8f, () => { if (gm != null) SoundFX.Play2D(gm.sfx, "thud", 0.6f); });     // Bassel lands on his back
        Cue(6, landAt, () => { if (gm != null) SoundFX.Play2D(gm.sfx, "bounce", 0.7f); });
        Cue(7, landAt + 0.6f, () => { if (gm != null) SoundFX.Play2D(gm.sfx, "bounce", 0.45f); });
        Cue(8, landAt + 1.0f, () => { if (gm != null) SoundFX.Play2D(gm.sfx, "bounce", 0.25f); });
        Cue(9, 31.0f, () => { if (gm != null) SoundFX.Play2D(gm.sfx, "creak", 0.6f); });

        // ----- evening falls: the sun sinks, the light gets colder and darker -----
        float dusk = Mathf.Clamp01(time / 32f);
        if (sun != null) sun.intensity = Mathf.Lerp(sunBase, 0.3f, dusk);
        RenderSettings.ambientLight = Color.Lerp(ambientStart, ambientEnd, dusk);
        if (crickets != null) crickets.volume = Mathf.Lerp(0.12f, 0.3f, dusk) * SoundFX.Master;

        // ----- the streetlights come on one after another, flickering -----
        for (int i = 0; i < lampHeads.Length; i++)
        {
            float on = 26.8f + i * 0.42f;
            bool lit = time >= on && !(time < on + 0.35f && Mathf.Repeat(time * 23f + i, 1f) < 0.45f);
            if (lit != lampLit[i])
            {
                SetLamp(i, lit);
                if (lit && time < on + 0.1f) SoundFX.Play3D("lampon", lampHeads[i].transform.position, 0.8f);
            }
        }

        // ----- a light flickers on in the Hale house, up on the top floor -----
        bool win = time >= 31.0f && Mathf.PerlinNoise(time * 6f, 0.5f) > 0.3f;
        if (haleWindow != null) haleWindow.sharedMaterial = win ? haleWindowOn : haleWindowOff;
        if (haleWindowLight != null) haleWindowLight.enabled = win;

        // ----- camera -----
        Vector3 camPos, look;
        Shot(time, out camPos, out look);
        ShowCaptain(time < 32.5f);
        if (gm != null && gm.player != null)
        {
            Vector3 d = look - camPos;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
            gm.player.SetView(camPos - Vector3.up * 1.6f, yaw, pitch);
        }
    }

    void Cue(int id, float at, System.Action a)
    {
        if (fired[id]) return;
        if (t >= at && t < at + 0.5f) { fired[id] = true; a(); }
        else if (t >= at + 0.5f) fired[id] = true;        // skipped past it
    }

    // first person: the camera is the captain's eyes, so his own body must not be drawn
    void ShowCaptain(bool show)
    {
        if (kids.Length == 0 || kids[0] == null) return;
        if (captainParts == null) captainParts = kids[0].GetComponentsInChildren<Renderer>(true);
        if (captainHidden == !show) return;
        captainHidden = !show;
        foreach (Renderer rd in captainParts) if (rd != null) rd.enabled = show;
    }

    void SetLamp(int i, bool on)
    {
        lampLit[i] = on;
        if (lampHeads[i] != null) lampHeads[i].sharedMaterial = on ? lampOn : lampOff;
        if (i < lampLights.Length && lampLights[i] != null) lampLights[i].enabled = on;
    }

    // ten shots, cut like a film
    void Shot(float time, out Vector3 pos, out Vector3 look)
    {
        Vector3 b = ball != null ? transform.InverseTransformPoint(ball.position) : Vector3.zero;
        Vector3 bas = KidPos(3, time);
        int shot;
        if (time < 5.5f)
        {   // 1. the whole street at sunset, the Hale house dark at the end
            float u = time / 5.5f;
            pos = Vector3.Lerp(new Vector3(-28f, 5.5f, -2.5f), new Vector3(-20f, 4.2f, -1.5f), u);
            look = Vector3.Lerp(new Vector3(14f, 2.5f, 0f), new Vector3(12f, 2f, 0f), u);
            shot = 1;
        }
        else if (time < 10.5f)
        {   // 2. running alongside the game, low
            pos = new Vector3(b.x - 1.5f, 1.1f, -6.2f);
            look = b + new Vector3(0.6f, 0.4f, 0f);
            shot = 2;
        }
        else if (time < 12.9f)
        {   // 3. over the captain's shoulder: Bassel in the box, calling for the ball
            Vector3 c = KidPos(0, time);
            pos = c + new Vector3(-2.2f, 1.55f, 0.9f);
            look = bas + new Vector3(0f, 1.1f, 0f);
            shot = 3;
        }
        else if (time < 14.0f)
        {   // 4. behind Bassel: RONALDO 7 on his back, the cross coming in
            pos = new Vector3(17f, 1.4f, -1.3f);
            look = Vector3.Lerp(bas + new Vector3(0f, 1.25f, 0f), b, 0.25f);
            shot = 4;
        }
        else if (time < 16.4f)
        {   // 5. from the side, in slow motion: the bicycle kick
            pos = new Vector3(15.9f, 0.9f, -3.3f);
            look = time < contactAt ? bas + new Vector3(0.3f, 1.2f, 0f) : b;
            shot = 5;
        }
        else if (time < 20.5f)
        {   // 6. following the ball over the fence onto the roof
            float u = (time - 16.4f) / 4.1f;
            pos = Vector3.Lerp(new Vector3(13.5f, 2.8f, -5.5f), new Vector3(17.5f, 6f, -7.5f), u);
            look = b;
            shot = 6;
        }
        else if (time < 26f)
        {   // 7. behind the kids, all looking up at the house (Bassel getting up)
            float u = (time - 20.5f) / 5.5f;
            pos = Vector3.Lerp(new Vector3(9.5f, 1.7f, -2.6f), new Vector3(10.6f, 1.65f, -2.3f), u);
            look = new Vector3(27f, 8.5f, 0.5f);
            shot = 7;
        }
        else if (time < 30.5f)
        {   // 8. down the street as the lights come on
            float u = (time - 26f) / 4.5f;
            pos = new Vector3(15.5f, 2.4f, 6.2f);
            look = Vector3.Lerp(new Vector3(-15f, 3f, 0f), new Vector3(-9f, 2.4f, -1f), u);
            shot = 8;
        }
        else if (time < 32.5f)
        {   // 9. the top window of the Hale house
            float u = (time - 30.5f) / 2f;
            pos = Vector3.Lerp(new Vector3(18.5f, 3.6f, -3.2f), new Vector3(19.3f, 3.9f, -3.1f), u);
            look = haleWindowPos;
            shot = 9;
        }
        else
        {   // 10. first person, through the captain's eyes: the friends gather round
            Vector3 c = KidPos(0, time);
            look = new Vector3(11.3f, 1.3f, 3f);
            Vector3 fwd = look - c; fwd.y = 0f; fwd.Normalize();
            // eye height, a little in front of where the face would be, with the slight sway of someone standing
            pos = c + new Vector3(0f, 1.36f, 0f) + fwd * 0.12f
                + new Vector3(Mathf.Sin(time * 0.9f) * 0.015f, Mathf.Sin(time * 1.7f) * 0.01f, Mathf.Cos(time * 0.7f) * 0.015f);
            look += new Vector3(0f, Mathf.Sin(time * 0.6f) * 0.03f, 0f);
            shot = 10;
        }

        // shots that follow the ball look smoothly, not jerkily
        if (shot == 2 || shot == 4 || shot == 5 || shot == 6)
        {
            if (smoothLook != shot) { lookS = look; smoothLook = shot; }
            lookS = Vector3.Lerp(lookS, look, 1f - Mathf.Exp(-6f * Time.deltaTime));
            look = lookS;
        }
        else smoothLook = -999f;

        pos = L(pos);
        look = L(look);
    }
}
