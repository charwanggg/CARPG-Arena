using UnityEngine;
public class TerrainOutlineLayer : MonoBehaviour
{
    // Matches OutlineRendererFeature.Settings.renderingLayerMask (bit 1).
    private const uint OutlineRenderingLayer = 1u << 1;

    private void OnEnable() => Apply();
    private void OnValidate() => Apply();

    public void Apply()
    {
        if (TryGetComponent(out UnityEngine.Terrain terrain))
            terrain.renderingLayerMask |= OutlineRenderingLayer;
    }
}
