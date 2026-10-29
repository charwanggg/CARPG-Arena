using UnityEngine;

public class CylinderAuraVFX : PreviewableVFX
{
    public bool FaceWorldX { get; set; } = true;
    private static readonly int DistortionId = Shader.PropertyToID("_DistoritionAmount");
    private static readonly int PerlinPowerId = Shader.PropertyToID("_PerlinPower");
    private static readonly int PerlinScaleId = Shader.PropertyToID("_PerlinScale");
    private static readonly int PerlinSpeedId = Shader.PropertyToID("_PerlinSpeed");
    private static readonly int VoronoiScaleId = Shader.PropertyToID("_VoronoiScale");
    private static readonly int VoronoiPowerId = Shader.PropertyToID("_VoronoiPower");
    private static readonly int VoronoiSpeedId = Shader.PropertyToID("_VoronoiSpeed");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [Header("Target")]
    [SerializeField] private Renderer TargetRenderer;
    [SerializeField, Min(0)] private int MaterialIndex;

    [Header("Animation")]
    [SerializeField, Min(0.01f)]
    [Tooltip("Runtime duration and the time span represented by all animation curves.")]
    private float Lifetime = 1f;

    [SerializeField] private AnimationCurve DistortionOverTime;
    [SerializeField] private AnimationCurve PerlinPowerOverTime;
    [SerializeField] private AnimationCurve PerlinScaleOverTime;
    [SerializeField] private AnimationCurve PerlinSpeedXOverTime;
    [SerializeField] private AnimationCurve PerlinSpeedYOverTime;
    [SerializeField] private AnimationCurve VoronoiScaleOverTime;
    [SerializeField] private AnimationCurve VoronoiPowerOverTime;
    [SerializeField] private AnimationCurve VoronoiSpeedXOverTime;
    [SerializeField] private AnimationCurve VoronoiSpeedYOverTime;
    [SerializeField] private bool DisappearAfter;
    [SerializeField, GradientUsage(true, ColorSpace.Linear)]
    private Gradient ColorOverTime = new Gradient();

    private MaterialPropertyBlock propertyBlock;
    private MaterialPropertyBlock originalPropertyBlock;
    private bool hasOriginalPropertyBlock;
    private bool isPlayingReverse;
    private bool destroyAfter;
    [SerializeField] private bool destroyAfterReverse;
    [SerializeField] private bool reverseWhenStop;

    protected override float AnimationDuration => Lifetime;

    public override void Play()
    {
        isPlayingReverse = false;
        destroyAfter = false;
        base.Play();
    }

    /// <summary>Plays all animation curves and the color gradient from 1 to 0.</summary>
    public void PlayReverse(bool destroyAfter = false)
    {
        isPlayingReverse = true;
        this.destroyAfter = destroyAfter;
        base.Play();
    }

    public override void Stop()
    {
        if (isPlayingReverse)
        {
            base.Stop();
        }
        else if (reverseWhenStop)
        {
            PlayReverse(destroyAfterReverse);
        }
        else
        {
            base.Stop();
        }
    }

    protected override void OnAnimationComplete()
    {
        if (isPlayingReverse || !reverseWhenStop || !Application.isPlaying)
        {
            base.Stop();
        }
        else
        {
            // Keep the final shader values visible until the owner stops the aura.
            HoldAtEnd();
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        if (hasOriginalPropertyBlock)
        {
            OnVFXStop();
        }
    }

    /// <summary>
    /// Copies the target material's current shader values into constant curves.
    /// This only changes this component's animation data, not the material.
    /// </summary>

    public void CopyMaterialValues()
    {
        if (!TryGetTargetMaterial(out Material material))
        {
            return;
        }

        CopyFloatToCurve(material, DistortionId, ref DistortionOverTime);
        CopyFloatToCurve(material, PerlinPowerId, ref PerlinPowerOverTime);
        CopyFloatToCurve(material, PerlinScaleId, ref PerlinScaleOverTime);

        if (material.HasProperty(PerlinSpeedId))
        {
            Vector4 perlinSpeed = material.GetVector(PerlinSpeedId);
            PerlinSpeedXOverTime = ConstantCurve(perlinSpeed.x);
            PerlinSpeedYOverTime = ConstantCurve(perlinSpeed.y);
        }

        CopyFloatToCurve(material, VoronoiScaleId, ref VoronoiScaleOverTime);
        CopyFloatToCurve(material, VoronoiPowerId, ref VoronoiPowerOverTime);

        if (material.HasProperty(VoronoiSpeedId))
        {
            Vector4 voronoiSpeed = material.GetVector(VoronoiSpeedId);
            VoronoiSpeedXOverTime = ConstantCurve(voronoiSpeed.x);
            VoronoiSpeedYOverTime = ConstantCurve(voronoiSpeed.y);
        }

        if (material.HasProperty(ColorId))
        {
            // GetVector returns the exact linear value stored for the shader
            // without the color-space conversion performed by Get/SetColor.
            Vector4 materialColor = material.GetVector(ColorId);
            Color color = new Color(
                materialColor.x,
                materialColor.y,
                materialColor.z,
                materialColor.w);
            ColorOverTime = new Gradient();
            ColorOverTime.colorSpace = ColorSpace.Linear;
            ColorOverTime.SetKeys(
                new[]
                {
                    new GradientColorKey(color, 0f),
                    new GradientColorKey(color, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(color.a, 0f),
                    new GradientAlphaKey(color.a, 1f)
                });
        }
    }

    protected override void OnVFXStart()
    {
        if (!TryResolveRenderer())
        {
            return;
        }

        if (Application.isPlaying)
        {
            TargetRenderer.enabled = true;
        }

        propertyBlock ??= new MaterialPropertyBlock();
        originalPropertyBlock ??= new MaterialPropertyBlock();

        TargetRenderer.GetPropertyBlock(originalPropertyBlock, MaterialIndex);
        hasOriginalPropertyBlock = true;
    }

    protected override void OnVFXUpdate(float time, float normalizedTime, float deltaTime)
    {
        if (TargetRenderer == null || !hasOriginalPropertyBlock)
        {
            return;
        }

        float curveTime = isPlayingReverse ? 1f - normalizedTime : normalizedTime;

        // Start from the renderer's current overrides so unrelated properties
        // set by other systems are preserved while this VFX is playing.
        TargetRenderer.GetPropertyBlock(propertyBlock, MaterialIndex);

        SetFloat(propertyBlock, DistortionId, DistortionOverTime, curveTime);
        SetFloat(propertyBlock, PerlinPowerId, PerlinPowerOverTime, curveTime);
        SetFloat(propertyBlock, PerlinScaleId, PerlinScaleOverTime, curveTime);
        propertyBlock.SetVector(PerlinSpeedId, new Vector4(
            Evaluate(PerlinSpeedXOverTime, curveTime),
            Evaluate(PerlinSpeedYOverTime, curveTime),
            0f,
            0f));

        SetFloat(propertyBlock, VoronoiScaleId, VoronoiScaleOverTime, curveTime);
        SetFloat(propertyBlock, VoronoiPowerId, VoronoiPowerOverTime, curveTime);
        propertyBlock.SetVector(VoronoiSpeedId, new Vector4(
            Evaluate(VoronoiSpeedXOverTime, curveTime),
            Evaluate(VoronoiSpeedYOverTime, curveTime),
            0f,
            0f));

        if (ColorOverTime != null)
        {
            // SetVector writes the linear HDR value verbatim. SetColor would
            // treat it as sRGB and convert it again in a Linear-color project.
            propertyBlock.SetVector(ColorId, ColorOverTime.Evaluate(curveTime));
        }

        TargetRenderer.SetPropertyBlock(propertyBlock, MaterialIndex);
    }

    void LateUpdate()
    {
        if (FaceWorldX)
            transform.rotation = Quaternion.LookRotation(Vector3.right, transform.up);
    }

    protected override void OnVFXStop()
    {
        if (TargetRenderer != null && hasOriginalPropertyBlock)
        {
            TargetRenderer.SetPropertyBlock(originalPropertyBlock, MaterialIndex);
        }

        hasOriginalPropertyBlock = false;

        bool completed = ElapsedTime >= Lifetime;

        if (Application.isPlaying && completed)
        {
            if (DisappearAfter && TargetRenderer != null)
            {
                TargetRenderer.enabled = false;
            }

            if (isPlayingReverse && destroyAfter)
            {
                Destroy(gameObject);
            }
        }
    }

    protected override void OnValidate()
    {
        base.OnValidate();
        MaterialIndex = Mathf.Max(0, MaterialIndex);
        Lifetime = Mathf.Max(0.01f, Lifetime);

        if (ColorOverTime != null)
        {
            ColorOverTime.colorSpace = ColorSpace.Linear;
        }
    }

    private void Reset()
    {
        TargetRenderer = GetComponent<Renderer>();
    }

    private bool TryResolveRenderer()
    {
        if (TargetRenderer == null)
        {
            TargetRenderer = GetComponent<Renderer>();
        }

        if (TargetRenderer == null)
        {
            Debug.LogWarning($"{nameof(CylinderAuraVFX)} requires a target Renderer.", this);
            return false;
        }

        if (MaterialIndex >= TargetRenderer.sharedMaterials.Length)
        {
            Debug.LogWarning(
                $"{nameof(CylinderAuraVFX)} material index {MaterialIndex} is outside " +
                $"the Renderer material range.",
                this);
            return false;
        }

        return true;
    }

    private bool TryGetTargetMaterial(out Material material)
    {
        material = null;

        if (!TryResolveRenderer())
        {
            return false;
        }

        material = TargetRenderer.sharedMaterials[MaterialIndex];
        if (material == null)
        {
            Debug.LogWarning(
                $"{nameof(CylinderAuraVFX)} has no material at index {MaterialIndex}.",
                this);
            return false;
        }

        return true;
    }

    private static void CopyFloatToCurve(
        Material material,
        int propertyId,
        ref AnimationCurve curve)
    {
        if (material.HasProperty(propertyId))
        {
            curve = ConstantCurve(material.GetFloat(propertyId));
        }
    }

    private static AnimationCurve ConstantCurve(float value)
    {
        return AnimationCurve.Constant(0f, 1f, value);
    }

    private static void SetFloat(
        MaterialPropertyBlock block,
        int propertyId,
        AnimationCurve curve,
        float normalizedTime)
    {
        if (curve != null)
        {
            block.SetFloat(propertyId, curve.Evaluate(normalizedTime));
        }
    }

    private static float Evaluate(AnimationCurve curve, float normalizedTime)
    {
        return curve != null ? curve.Evaluate(normalizedTime) : 0f;
    }
}
