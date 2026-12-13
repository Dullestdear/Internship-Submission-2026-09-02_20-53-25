using System.Collections.Generic;
using UnityEngine;

// World space health pips above a unit: one small cube per point of max health.
// They are built at runtime so the game needs no extra prefabs, sprites or canvases.

public class HealthPips : MonoBehaviour
{
    private const float PipSize = 0.1f;
    private const float PipSpacing = 0.14f;
    private const float Height = 1.15f;

    private static readonly Dictionary<Team, Material> Materials = new Dictionary<Team, Material>();
    private static Shader pipShader;

    private Unit owner;
    private readonly List<Transform> pips = new List<Transform>();

    public static HealthPips Attach(Unit unit)
    {
        GameObject root = new GameObject($"Pips {unit.DisplayName}");
        HealthPips component = root.AddComponent<HealthPips>();
        component.owner = unit;
        component.Build(unit.MaxHealth);
        return component;
    }

    private void Build(int count)
    {
        Material material = MaterialFor(owner.Side);
        if (material == null)
        {
            return;
        }

        for (int i = 0; i < count; i++)
        {
            GameObject pip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pip.name = $"Pip {i}";
            pip.transform.SetParent(transform, false);

            // Painting uses maths raycasts, so the primitive's collider is pure overhead
            Collider collider = pip.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            pip.GetComponent<Renderer>().sharedMaterial = material;
            pip.transform.localScale = Vector3.one * PipSize;
            pip.transform.localRotation = Quaternion.identity;
            pips.Add(pip.transform);
        }

        Layout();
    }

    private static Material MaterialFor(Team side)
    {
        if (Materials.TryGetValue(side, out Material existing) && existing != null)
        {
            return existing;
        }

        if (pipShader == null)
        {
            // URP first, then anything that will at least render the pips
            pipShader = Shader.Find("Universal Render Pipeline/Lit");
            if (pipShader == null)
            {
                pipShader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            if (pipShader == null)
            {
                pipShader = Shader.Find("Unlit/Color");
            }

            if (pipShader == null)
            {
                pipShader = Shader.Find("Sprites/Default");
            }

            if (pipShader == null)
            {
                Debug.LogWarning("[HealthPips] No usable shader found, health pips disabled.");
                return null;
            }
        }

        Material material = new Material(pipShader)
        {
            name = side == Team.Player ? "Pip Player" : "Pip Enemy",
            color = side == Team.Player ? new Color(0.38f, 0.85f, 0.45f) : new Color(0.92f, 0.35f, 0.31f)
        };

        Materials[side] = material;
        return material;
    }

    public void Refresh()
    {
        if (owner == null)
        {
            return;
        }

        for (int i = 0; i < pips.Count; i++)
        {
            bool alive = i < owner.Health;
            if (pips[i].gameObject.activeSelf != alive)
            {
                pips[i].gameObject.SetActive(alive);
            }
        }

        Layout();
    }

    private void LateUpdate()
    {
        // The owner can die and be destroyed before this object is cleaned up
        if (owner == null || !owner.IsAlive)
        {
            Destroy(gameObject);
            return;
        }

        Camera view = Camera.main;
        transform.position = owner.transform.position + Vector3.up * Height;

        // Billboard the row so it always reads horizontally on screen
        if (view != null)
        {
            transform.rotation = view.transform.rotation;
        }
    }

    private void Layout()
    {
        int visible = 0;
        foreach (Transform pip in pips)
        {
            if (pip.gameObject.activeSelf)
            {
                visible++;
            }
        }

        int index = 0;
        foreach (Transform pip in pips)
        {
            if (!pip.gameObject.activeSelf)
            {
                continue;
            }

            float offset = (index - (visible - 1) * 0.5f) * PipSpacing;
            pip.localPosition = new Vector3(offset, 0f, 0f);
            index++;
        }
    }

    public void Dispose()
    {
        Destroy(gameObject);
    }
}
