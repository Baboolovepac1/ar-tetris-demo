using System;
using UnityEngine;
using Object = UnityEngine.Object;

// Turns the sprite of each block into a lit 3D rounded cube, or a flat bevelled tile
// when the 2D look is picked in Settings.
public static class Block3DView
{
    private const string MaterialResource = "Block3DMaterial";
    private const string FlatPrefKey = "ARTetris.FlatBlocks";
    private const int FlatSortingOrder = 5;       // above the grid cells
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private static Material litMaterial;
    private static Material flatMaterial;
    private static MaterialPropertyBlock propertyBlock;

    // Fired after the block look changes, so other block drawers (the ghost) can follow.
    public static event Action StyleChanged;

    public static bool Flat
    {
        get => PlayerPrefs.GetInt(FlatPrefKey, 0) == 1;
        set
        {
            if (value == Flat)
                return;
            PlayerPrefs.SetInt(FlatPrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
            RestyleAll();
            StyleChanged?.Invoke();
        }
    }

    public static Mesh CurrentMesh => Flat ? FlatTileMesh.Shared : RoundedCubeMesh.Shared;

    public static void Apply(Transform shape, Color color)
    {
        SceneLighting.EnsureKeyLight();

        foreach (SpriteRenderer sprite in shape.GetComponentsInChildren<SpriteRenderer>(true))
        {
            GameObject block = sprite.gameObject;
            Object.DestroyImmediate(sprite);
            AddBlock(block, color);
        }
    }

    // A new block in the current look (used by the block puzzle mode).
    public static Transform CreateBlock(Transform parent, Color color)
    {
        SceneLighting.EnsureKeyLight();
        var block = new GameObject("Block") { tag = "Block" };
        block.transform.SetParent(parent, false);
        AddBlock(block, color);
        return block.transform;
    }

    // Recolors blocks that were already converted.
    public static void SetColor(Transform shape, Color color)
    {
        foreach (MeshRenderer renderer in shape.GetComponentsInChildren<MeshRenderer>(true))
            ApplyColor(renderer, color);
    }

    // Recolors a single block (used by the line clear flash).
    public static void Tint(Renderer block, Color color)
    {
        ApplyColor(block, color);
    }

    public static Color GetColor(Renderer block)
    {
        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();
        block.GetPropertyBlock(propertyBlock);
        return propertyBlock.GetColor(ColorId);
    }

    private static void AddBlock(GameObject block, Color color)
    {
        block.AddComponent<MeshFilter>();
        var renderer = block.AddComponent<MeshRenderer>();
        Style(block.GetComponent<MeshFilter>(), renderer);
        ApplyColor(renderer, color);
    }

    private static void Style(MeshFilter filter, MeshRenderer renderer)
    {
        bool flat = Flat;
        filter.sharedMesh = flat ? FlatTileMesh.Shared : RoundedCubeMesh.Shared;
        renderer.sharedMaterial = flat ? GetFlatMaterial() : GetLitMaterial();
        renderer.sortingOrder = flat ? FlatSortingOrder : 0;
        renderer.shadowCastingMode = flat ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
    }

    // Every block already on screen (board, falling shape, previews) switches look.
    private static void RestyleAll()
    {
        foreach (MeshFilter filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (filter.sharedMesh != RoundedCubeMesh.Shared && filter.sharedMesh != FlatTileMesh.Shared)
                continue;
            var renderer = filter.GetComponent<MeshRenderer>();
            if (renderer == null)
                continue;
            if (renderer.sharedMaterial == litMaterial || renderer.sharedMaterial == flatMaterial || filter.CompareTag("Block"))
                Style(filter, renderer);
        }
    }

    private static void ApplyColor(Renderer renderer, Color color)
    {
        if (propertyBlock == null)
            propertyBlock = new MaterialPropertyBlock();

        renderer.GetPropertyBlock(propertyBlock);
        propertyBlock.SetColor(ColorId, color);
        propertyBlock.SetColor(BaseColorId, color);
        renderer.SetPropertyBlock(propertyBlock);
    }

    private static Material GetLitMaterial()
    {
        if (litMaterial != null)
            return litMaterial;

        litMaterial = Resources.Load<Material>(MaterialResource);
        if (litMaterial == null)
        {
            Debug.LogWarning("Block3DMaterial not found in Resources, falling back to a runtime material.");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            litMaterial = new Material(shader);
        }
        return litMaterial;
    }

    // Unlit, uses the mesh's vertex shading times the block colour.
    private static Material GetFlatMaterial()
    {
        if (flatMaterial == null)
            flatMaterial = new Material(Shader.Find("Sprites/Default")) { name = "FlatBlock" };
        return flatMaterial;
    }
}
