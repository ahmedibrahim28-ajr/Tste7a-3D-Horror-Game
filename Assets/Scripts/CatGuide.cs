using UnityEngine;

// The cat from the ground floor, back on the roof after you fell through it.
// It walks the safe way to the ball (around every rotten patch of boards),
// waits for you when you fall behind, meows to call you, and sits by the ball purring when it gets there.
public class CatGuide : MonoBehaviour
{
    public Vector3[] path = new Vector3[0];   // corners of the safe way, in the floor's own space (first = where you start)
    public float speed = 2.4f;                // you walk at 3.5, so it is easy to keep up
    public float waitDistance = 3.4f;         // it stops and waits when you are further away than this
    public CatAnim anim;

    LevelInfo level;
    int idx;
    bool arrived;
    float soundTimer, walkBlend;

    public bool Arrived { get { return arrived; } }

    void Awake() { level = GetComponentInParent<LevelInfo>(); }

    Vector3 P(int i) { return level.transform.TransformPoint(path[i]); }

    // called by the GameManager when you come back up to the roof
    public void Begin()
    {
        if (level == null) level = GetComponentInParent<LevelInfo>();
        gameObject.SetActive(true);
        arrived = path.Length < 2;
        idx = 1;
        if (path.Length > 0) transform.position = P(0);
        if (!arrived)
        {
            // start a step ahead of you on the safe way, so you see it right away
            Vector3 d = P(1) - P(0); d.y = 0;
            transform.position = P(0) + d.normalized * Mathf.Min(1.5f, d.magnitude * 0.9f);
            Face(d, 1f);
        }
        soundTimer = 0.8f;
        walkBlend = 0f;
        if (anim != null) anim.walk = 0f;
    }

    public void Stop() { gameObject.SetActive(false); }

    void Face(Vector3 dir, float k)
    {
        dir.y = 0;
        if (dir.sqrMagnitude < 0.0001f) return;
        // the model looks along -X, so turn it a quarter so that -X points where it is going
        Quaternion want = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(0f, 90f, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, want, k);
    }

    void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null || level == null || !gm.IsLive || gm.current != level)
        {
            if (anim != null) anim.walk = 0f;
            return;
        }

        Vector3 me = transform.position;
        Vector3 toPlayer = gm.player.transform.position - me; toPlayer.y = 0;
        float dp = toPlayer.magnitude;
        bool moving = false;
        float turn = 1f - Mathf.Exp(-8f * Time.deltaTime);
        soundTimer -= Time.deltaTime;

        if (!arrived)
        {
            if (dp <= waitDistance && !gm.player.hidden)
            {
                Vector3 target = P(idx);
                Vector3 flat = target - me; flat.y = 0;
                float sp = speed * (dp < 1.4f ? 1.3f : 1f);        // trots a little faster when you are right behind it
                if (flat.magnitude <= sp * Time.deltaTime + 0.02f)
                {
                    transform.position = new Vector3(target.x, me.y, target.z);
                    idx++;
                    if (idx >= path.Length) { arrived = true; soundTimer = 0.5f; }
                }
                else
                {
                    transform.position = me + flat.normalized * sp * Time.deltaTime;
                    Face(flat, turn);
                    moving = true;
                }
            }
            else
            {
                // you fell behind: it turns round and calls you
                Face(toPlayer, turn * 0.5f);
                if (soundTimer <= 0f)
                {
                    soundTimer = Random.Range(2.8f, 4f);
                    SoundFX.Play3D("meow", me, 0.6f);
                }
            }
        }
        else
        {
            // made it: sits by the ball, looks at you and purrs
            if (dp > 0.6f) Face(toPlayer, turn * 0.4f);
            if (soundTimer <= 0f && dp < 7f)
            {
                soundTimer = Random.Range(3.5f, 5f);
                SoundFX.Play3D(dp < 3f ? "purr" : "meow", me, 0.6f);
            }
        }

        walkBlend = Mathf.MoveTowards(walkBlend, moving ? 1f : 0f, Time.deltaTime * 6f);
        if (anim != null) { anim.walk = walkBlend; anim.happy = arrived ? 1f : 0.6f; }
    }
}
