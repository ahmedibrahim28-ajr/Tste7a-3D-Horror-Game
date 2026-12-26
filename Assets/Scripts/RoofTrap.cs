using UnityEngine;

// A patch of old wooden boards on the roof.
//   real = true : the boards are rotten. Step on them and they give way, and you fall back down to the second floor.
//   real = false: a harmless patch that looks exactly the same (so you cannot simply avoid every patch).
// Real traps creak quietly when you come close, so a careful player can hear them.
public class RoofTrap : MonoBehaviour
{
    public bool real = true;
    public Transform boards;          // the loose planks (each child falls on its own)
    public Collider floorCollider;    // what you stand on while the boards are still there
    public GameObject brokenRim;      // jagged plank ends, shown once the hole is open
    public Collider barrier;          // stops you from walking into an open hole later
    public float warnDistance = 1.9f; // how close you must be to hear the wood creak

    [System.NonSerialized] public bool broken;
    [System.NonSerialized] public bool holeLeft;   // the hole stays open after you fell through it (until a new game)

    Vector3[] restPos;
    Quaternion[] restRot;
    Vector3[] vel, spin;
    float fallT = -1f;
    float creakTimer;

    void Init()
    {
        if (restPos != null || boards == null) return;
        int n = boards.childCount;
        restPos = new Vector3[n]; restRot = new Quaternion[n];
        vel = new Vector3[n]; spin = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            restPos[i] = boards.GetChild(i).localPosition;
            restRot[i] = boards.GetChild(i).localRotation;
        }
    }

    public void ResetTrap()
    {
        Init();
        fallT = -1f;
        creakTimer = Random.Range(0.3f, 1.5f);
        if (boards != null)
        {
            boards.gameObject.SetActive(true);
            for (int i = 0; i < boards.childCount; i++)
            {
                boards.GetChild(i).localPosition = restPos[i];
                boards.GetChild(i).localRotation = restRot[i];
            }
        }
        if (holeLeft) { ShowHole(); return; }
        broken = false;
        if (floorCollider != null) floorCollider.enabled = true;
        if (barrier != null) barrier.enabled = false;
        if (brokenRim != null) brokenRim.SetActive(false);
    }

    // true when the player is standing well on the boards (not just brushing the edge)
    public bool Contains(Vector3 p)
    {
        Vector3 l = p - transform.position;
        return Mathf.Abs(l.x) < 0.55f && Mathf.Abs(l.z) < 0.55f;
    }

    public void Break()
    {
        Init();
        broken = true;
        if (floorCollider != null) floorCollider.enabled = false;
        if (brokenRim != null) brokenRim.SetActive(true);
        fallT = 0f;
        for (int i = 0; i < vel.Length; i++)
        {
            vel[i] = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.5f, 0.6f), Random.Range(-0.6f, 0.6f));
            spin[i] = new Vector3(Random.Range(-260f, 260f), Random.Range(-90f, 90f), Random.Range(-260f, 260f));
        }
        SoundFX.Play3D("snap", transform.position, 1f);
        SoundFX.Play3D("crash", transform.position, 0.7f);
    }

    void ShowHole()
    {
        broken = true;
        if (boards != null) boards.gameObject.SetActive(false);
        if (floorCollider != null) floorCollider.enabled = false;
        if (brokenRim != null) brokenRim.SetActive(true);
        if (barrier != null) barrier.enabled = true;
    }

    void Update()
    {
        // the broken planks tumble down into the dark
        if (fallT >= 0f && boards != null)
        {
            fallT += Time.deltaTime;
            for (int i = 0; i < boards.childCount && i < vel.Length; i++)
            {
                Transform b = boards.GetChild(i);
                vel[i].y -= 9.8f * Time.deltaTime;
                b.localPosition += vel[i] * Time.deltaTime;
                b.localRotation *= Quaternion.Euler(spin[i] * Time.deltaTime);
            }
            if (fallT > 2.2f) { boards.gameObject.SetActive(false); fallT = -1f; }
        }

        // a quiet warning: rotten wood creaks under the weight of the roof when you come near
        if (!real || broken) return;
        GameManager gm = GameManager.I;
        if (gm == null || gm.state != GameManager.State.Playing || gm.current == null || !transform.IsChildOf(gm.current.transform)) return;
        Vector3 d = gm.player.transform.position - transform.position; d.y = 0;
        if (d.magnitude > warnDistance) return;
        creakTimer -= Time.deltaTime;
        if (creakTimer <= 0f)
        {
            creakTimer = Random.Range(1.6f, 2.8f);
            SoundFX.Play3D("creak", transform.position, 0.55f);
        }
    }
}
