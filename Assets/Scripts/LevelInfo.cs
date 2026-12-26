using UnityEngine;

// Sits on each floor ("Floor 1", "Floor 2", "Roof"). Holds the important references.
public class LevelInfo : MonoBehaviour
{
    public const float T = 1.5f;          // size of one tile

    public string floorName = "FLOOR";
    public int tilesX, tilesY;           // size of the floor in tiles
    public Transform playerStart;        // where you arrive (this is the checkpoint)
    public Transform stairsTrigger;      // walk here to go to the next floor
    public Transform laundryParent;      // roof only: hanging sheets that slow you down
    public bool hasCat;
    public bool isRoof;

    [System.NonSerialized] public bool[,] open;
    [System.NonSerialized] public bool stairsOpen;

    public Vector3 TileToWorld(int x, int y)
    {
        return transform.position + new Vector3(x * T, 0, y * T);
    }

    public Vector2Int WorldToTile(Vector3 p)
    {
        Vector3 l = p - transform.position;
        int x = Mathf.Clamp(Mathf.RoundToInt(l.x / T), 0, tilesX - 1);
        int y = Mathf.Clamp(Mathf.RoundToInt(l.z / T), 0, tilesY - 1);
        return new Vector2Int(x, y);
    }

    public bool IsOpen(int x, int y) { return open[x, y]; }

    // Looks at the real walls in the scene (everything inside the "Walls" folder)
    public void ComputeGrid()
    {
        Physics.SyncTransforms();
        open = new bool[tilesX, tilesY];
        for (int x = 0; x < tilesX; x++)
        {
            for (int y = 0; y < tilesY; y++)
            {
                Vector3 c = TileToWorld(x, y) + Vector3.up * 1.5f;
                Collider[] hits = Physics.OverlapBox(c, new Vector3(T * 0.4f, 1f, T * 0.4f));
                bool blocked = false;
                foreach (Collider h in hits)
                {
                    if (h.GetComponentInParent<BlocksGhost>() != null) { blocked = true; break; }
                }
                open[x, y] = !blocked;
            }
        }
    }

    public Vector3 RandomTilePosition(Vector3 from, float minDist, float maxDist)
    {
        for (int i = 0; i < 300; i++)
        {
            int x = Random.Range(1, tilesX - 1);
            int y = Random.Range(1, tilesY - 1);
            if (!open[x, y]) continue;
            Vector3 p = TileToWorld(x, y);
            Vector3 d = p - from; d.y = 0;
            if (d.magnitude >= minDist && d.magnitude <= maxDist) return p;
        }
        return Vector3.zero;
    }

    public Vector3 RandomFarPosition(Vector3 from, float minDist)
    {
        Vector3 p = RandomTilePosition(from, minDist, 999f);
        if (p == Vector3.zero) p = playerStart.position;
        return p;
    }
}
