using UnityEngine;

// Overlay states the battle director can paint onto a tile.
public enum TileOverlay
{
    None,
    Move,
    Attack,
    Select
}

// One grid cell. Doubles as the A* node (costs + parent) and as the visual cell
// (checkerboard colour + highlight overlay).

public class Tile : MonoBehaviour
{
    // ---------------------------------------------------------------- pathfinding

    // true by default, set to false when an obstacle is spawned on this tile
    public bool isWalkable = true;
    public int gcost;
    public int hcost;
    public int fcost => gcost + hcost;
    public Tile previousTile;

    // grid coordinates, used by the Manhattan heuristic
    public int gridX;
    public int gridZ;

    // runtime occupancy, owned by Unit.PlaceOnGrid / Unit.ReleaseTile
    public Unit occupant;

    // ---------------------------------------------------------------- visuals

    [SerializeField] private Color basecolor;
    [SerializeField] private Color offsetcolor;
    [SerializeField] private GameObject highlight;
    [SerializeField] private Renderer meshrenderer;

    private static readonly Color HoverColour = new Color(1f, 0.86f, 0.32f, 0.65f);
    private static readonly Color MoveColour = new Color(0.20f, 0.48f, 0.95f, 0.55f);
    private static readonly Color AttackColour = new Color(0.95f, 0.25f, 0.20f, 0.70f);
    private static readonly Color SelectColour = new Color(0.25f, 0.90f, 0.85f, 0.70f);

    private Renderer highlightRenderer;
    private TileOverlay overlay = TileOverlay.None;
    private bool hovered;

    private void Awake()
    {
        if (highlight != null)
        {
            highlightRenderer = highlight.GetComponentInChildren<Renderer>();

            // The overlay is painted one hair above the tile so it never z-fights with it
            highlight.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            highlight.SetActive(false);
        }
    }

    public bool IsFree => isWalkable && occupant == null;

    // Changing the colour of materials for the grid prefab
    public void Init(bool offset)
    {
        if (meshrenderer != null)
        {
            meshrenderer.material.color = offset ? offsetcolor : basecolor;
        }
    }

    public void SetHover(bool value)
    {
        if (hovered == value)
        {
            return;
        }

        hovered = value;
        RefreshHighlight();
    }

    public void SetOverlay(TileOverlay value)
    {
        if (overlay == value)
        {
            return;
        }

        overlay = value;
        RefreshHighlight();
    }

    // Priority: attack target > selected unit > hovered cell > movement range
    private void RefreshHighlight()
    {
        if (highlight == null)
        {
            return;
        }

        Color colour;
        switch (overlay)
        {
            case TileOverlay.Attack:
                colour = AttackColour;
                break;
            case TileOverlay.Select:
                colour = SelectColour;
                break;
            case TileOverlay.Move when !hovered:
                colour = MoveColour;
                break;
            default:
                if (!hovered)
                {
                    highlight.SetActive(false);
                    return;
                }

                colour = HoverColour;
                break;
        }

        highlight.SetActive(true);
        if (highlightRenderer != null)
        {
            highlightRenderer.material.color = colour;
        }
    }
}
