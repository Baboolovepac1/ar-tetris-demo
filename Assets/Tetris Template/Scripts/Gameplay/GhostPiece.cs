using System.Collections.Generic;
using UnityEngine;

// Shows a see-through copy of the falling shape where it would land.
public class GhostPiece : MonoBehaviour
{
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [Tooltip("Transparent block material.")]
    public Material material;
    [Range(0f, 1f)]
    public float opacity = 0.3f;
    [Tooltip("Ghost blocks are drawn slightly smaller than real ones.")]
    public float blockScale = 0.92f;

    private readonly List<MeshRenderer> blocks = new List<MeshRenderer>();
    private MaterialPropertyBlock properties;
    private TetrisShape paintedFor;

    void LateUpdate()
    {
        TetrisShape shape = Managers.Game.currentShape;
        int distance = 0;
        bool visible = material != null && shape != null && Managers.Game.State is GamePlayState &&
                       (distance = Managers.Grid.DropDistance(shape.transform)) > 0;

        int used = 0;
        if (visible)
        {
            foreach (Transform child in shape.transform)
            {
                if (!child.CompareTag("Block"))
                    continue;

                MeshRenderer block = GetBlock(used++);
                Transform t = block.transform;
                t.SetPositionAndRotation(child.position + Vector3.down * distance, child.rotation);
                t.localScale = child.lossyScale * blockScale;
                block.gameObject.SetActive(true);
            }

            if (paintedFor != shape)
                Paint(shape);
        }

        for (int b = used; b < blocks.Count; b++)
            blocks[b].gameObject.SetActive(false);
    }

    void OnEnable()
    {
        Block3DView.StyleChanged += Restyle;
    }

    void OnDisable()
    {
        Block3DView.StyleChanged -= Restyle;
    }

    // Follows the 3D / 2D block look picked in Settings.
    private void Restyle()
    {
        foreach (MeshRenderer block in blocks)
            block.GetComponent<MeshFilter>().sharedMesh = Block3DView.CurrentMesh;
    }

    private MeshRenderer GetBlock(int index)
    {
        while (blocks.Count <= index)
        {
            var go = new GameObject("GhostBlock");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = Block3DView.CurrentMesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = 3; // under flat blocks, above the grid
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            blocks.Add(renderer);
            paintedFor = null;
        }
        return blocks[index];
    }

    private void Paint(TetrisShape shape)
    {
        if (properties == null)
            properties = new MaterialPropertyBlock();

        Color color = Managers.Palette.ColorFor(shape.index);
        color.a = opacity;
        properties.SetColor(ColorId, color);
        foreach (MeshRenderer block in blocks)
            block.SetPropertyBlock(properties);
        paintedFor = shape;
    }
}
