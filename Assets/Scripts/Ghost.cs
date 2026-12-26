using UnityEngine;
using System.Collections.Generic;

public enum GhostType
{
    Wraith,    // normal ghost
    Shadow,    // turns your flashlight OFF when it is close
    Runner,    // very fast, but chases for a short time
    Blinker    // teleports close to you every few seconds
}

// The ghost appears far away, chases you for a while, then disappears and comes back later.
// You can hide from it in a wardrobe or under a table.
public class Ghost : MonoBehaviour
{
    public GhostType type = GhostType.Wraith;
    public float speed = 2.8f;       // player walks at 3.5 and runs at 5.5
    public float chaseTime = 20f;    // how long it chases you
    public float hideTime = 14f;     // how long it stays away
    public float firstDelay = 25f;   // seconds before the first appearance

    LevelInfo level;
    Transform visual;
    bool active;
    float timer, pathTimer, whisperTimer, blinkTimer, searchTimer;
    Vector2Int nextTile;

    public bool IsActive { get { return active; } }

    void Awake()
    {
        level = GetComponentInParent<LevelInfo>();
        visual = transform.Find("Visual");
    }

    public void ResetGhost()
    {
        active = false;
        timer = firstDelay;
        searchTimer = 0;
        if (visual != null) visual.gameObject.SetActive(false);
    }

    // a loud noise wakes the ghost up
    public void Alert()
    {
        if (!active && timer > 1f) timer = 1f;
    }

    public float FlatDistance(Vector3 p)
    {
        Vector3 d = p - transform.position;
        d.y = 0;
        return d.magnitude;
    }

    void Update()
    {
        GameManager gm = GameManager.I;
        if (gm == null || !gm.IsLive || gm.current != level) return;

        timer -= Time.deltaTime;

        if (!active)
        {
            if (timer <= 0) Appear(gm);
            return;
        }

        if (timer <= 0) { Disappear(); return; }
        Chase(gm);
    }

    void Appear(GameManager gm)
    {
        transform.position = level.RandomFarPosition(gm.player.transform.position, 14f);
        active = true;
        timer = chaseTime;
        pathTimer = 0;
        searchTimer = 0;
        blinkTimer = 5f;
        whisperTimer = 0;
        visual.gameObject.SetActive(true);

        SoundFX.Play3D(type == GhostType.Runner ? "scare" : "whisper", transform.position, 0.8f);
        gm.Scare();
    }

    void Disappear()
    {
        active = false;
        timer = hideTime;
        visual.gameObject.SetActive(false);
    }

    void Chase(GameManager gm)
    {
        Vector3 pos = transform.position;
        Vector3 pp = gm.player.transform.position;
        bool playerHidden = gm.player.hidden && gm.hiddenSpot != null;
        if (playerHidden) pp = gm.hiddenSpot.transform.position;

        // whisper so you can hear where it is
        whisperTimer -= Time.deltaTime;
        if (whisperTimer <= 0)
        {
            whisperTimer = 5f;
            SoundFX.Play3D("whisper", pos, 0.4f);
        }

        // Blinker: teleport near the player
        if (type == GhostType.Blinker && !playerHidden)
        {
            blinkTimer -= Time.deltaTime;
            if (blinkTimer <= 0)
            {
                blinkTimer = 6f;
                Vector3 np = level.RandomTilePosition(pp, 6f, 10f);
                if (np != Vector3.zero)
                {
                    transform.position = np;
                    pos = np;
                    SoundFX.Play3D("blink", np, 0.7f);
                    nextTile = level.WorldToTile(np);
                }
            }
        }

        Vector2Int gt = level.WorldToTile(pos);
        Vector2Int pt = level.WorldToTile(pp);

        pathTimer -= Time.deltaTime;
        if (pathTimer <= 0 || gt == nextTile)
        {
            pathTimer = 0.25f;
            nextTile = (gt == pt) ? pt : NextStep(gt, pt);
        }

        Vector3 target = (gt == pt) ? pp : level.TileToWorld(nextTile.x, nextTile.y);
        Vector3 flat = target - pos;
        flat.y = 0;

        // searching your hiding place
        bool searching = playerHidden && FlatDistance(pp) < 2.4f;
        if (!searching && flat.magnitude > 0.05f)
        {
            pos += flat.normalized * Mathf.Min(speed * Time.deltaTime, flat.magnitude);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), 8f * Time.deltaTime);
        }
        pos.y = 0;
        transform.position = pos;
        visual.localPosition = new Vector3(0, Mathf.Sin(Time.time * 2f) * 0.12f, 0);

        if (searching)
        {
            searchTimer += Time.deltaTime;
            if (searchTimer > 3.5f)
            {
                searchTimer = 0;
                // the ghost only finds you if it saw you hide
                if (gm.hideSeen)
                {
                    gm.PlayerDied("The ghost saw you hide!");
                }
                else
                {
                    gm.Show("The ghost did not find you. It leaves...", 3f);
                    Disappear();
                }
            }
            return;
        }
        searchTimer = 0;

        if (!playerHidden && FlatDistance(pp) < 1.0f)
            gm.PlayerDied("The ghost caught you!");
    }

    // Shortest path (BFS) on the tile grid
    Vector2Int NextStep(Vector2Int from, Vector2Int to)
    {
        int w = level.tilesX, h = level.tilesY;
        var prev = new Vector2Int[w, h];
        var seen = new bool[w, h];
        var q = new Queue<Vector2Int>();
        q.Enqueue(from);
        seen[from.x, from.y] = true;
        Vector2Int[] dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        while (q.Count > 0)
        {
            Vector2Int c = q.Dequeue();
            if (c == to) break;
            foreach (Vector2Int d in dirs)
            {
                Vector2Int n = c + d;
                if (n.x < 0 || n.y < 0 || n.x >= w || n.y >= h) continue;
                if (seen[n.x, n.y] || !level.IsOpen(n.x, n.y)) continue;
                seen[n.x, n.y] = true;
                prev[n.x, n.y] = c;
                q.Enqueue(n);
            }
        }

        if (!seen[to.x, to.y]) return from;
        Vector2Int cur = to;
        while (prev[cur.x, cur.y] != from) cur = prev[cur.x, cur.y];
        return cur;
    }
}
