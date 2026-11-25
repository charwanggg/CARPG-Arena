using UnityEngine;

// Add this to an outlined object (or its parent) to color child renderers and terrains.
[ExecuteAlways]
public sealed class PerObjectOutlineColor : MonoBehaviour
{
    private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

    [ColorUsage(true, true)]
    [SerializeField] private Color outlineColor = new(0.91116875f, 0.047169685f, 1f, 1f);

    public Color OutlineColor
    {
        get => outlineColor;
        set
        {
            outlineColor = value;
            Apply();
        }
    }

    private void OnEnable() => Apply();

    private void OnValidate() => Apply();

    private void OnTransformChildrenChanged() => Apply();

    public void Apply()
    {
        var block = new MaterialPropertyBlock();

        foreach (Renderer target in GetComponentsInChildren<Renderer>(true))
        {
            target.GetPropertyBlock(block);
            block.SetColor(OutlineColorId, outlineColor);
            target.SetPropertyBlock(block);
            block.Clear();
        }

        // Unity Terrain is not a Renderer and has its own property block API.
        foreach (UnityEngine.Terrain target in GetComponentsInChildren<UnityEngine.Terrain>(true))
        {
            target.GetSplatMaterialPropertyBlock(block);
            block.SetColor(OutlineColorId, outlineColor);
            target.SetSplatMaterialPropertyBlock(block);
            block.Clear();
        }
    }
}
