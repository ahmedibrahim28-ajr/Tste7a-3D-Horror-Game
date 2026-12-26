using UnityEngine;

public enum InteractKind { Hide, Search, Pickup, Door, Cat, Puzzle }
public enum ItemType { Nothing, Key, Battery, CatFood, Note, Ball, Lore, Toy }

// Put this on anything the player can use with the E key.
public class Interactable : MonoBehaviour
{
    public InteractKind kind;
    public string label = "Use";            // text shown at the bottom of the screen

    public ItemType item = ItemType.Nothing; // Search: what is hidden inside.  Pickup: what you get.
    [TextArea] public string noteText = "";  // used when item = Note
    public float findChance = 0.3f;          // Hide: chance the ghost finds you (0 to 1)
    public Transform hidePoint;              // Hide: where you stand while hiding
    public Transform exitPoint;              // Hide: where you stand when you come out
    public string answer = "";               // Puzzle: the right symbols

    [System.NonSerialized] public bool used;
    [System.NonSerialized] public bool disabled;   // switched off for good (for example a door that is already open)

    public void ResetState()
    {
        used = false;
        disabled = false;
        gameObject.SetActive(true);
        Openable op = GetComponentInParent<Openable>();
        if (op != null) op.SnapTo(op.restOpen);
    }
}
