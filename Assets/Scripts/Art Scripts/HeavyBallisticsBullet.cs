using UnityEngine;

public class HeavyBallisticsBullet : MonoBehaviour
{
    const float VoronoiStartPower = 10f;
    const float VoronoiLerpDuration = 0.1f;
    static readonly int VoronoiPowerId = Shader.PropertyToID("_VoronoiPower");

    [SerializeField] MeshRenderer body;
    [SerializeField] MeshRenderer core;
    [SerializeField] MeshRenderer tip;
    [SerializeField] GameObject trail1;
    [SerializeField] GameObject trail2;
    [SerializeField] ParticleSystem ps;

    MaterialPropertyBlock materialProperties;

    float bodyInitialVoronoiPower;
    float coreInitialVoronoiPower;
    float tipInitialVoronoiPower;
    float lifetime;
    bool isLerping;

    void Awake()
    {
        materialProperties = new MaterialPropertyBlock();
    }

    void OnEnable()
    {
        bodyInitialVoronoiPower = GetInitialVoronoiPower(body);
        coreInitialVoronoiPower = GetInitialVoronoiPower(core);
        tipInitialVoronoiPower = GetInitialVoronoiPower(tip);

        lifetime = 0f;
        isLerping = true;
        SetVoronoiPower(VoronoiStartPower, VoronoiStartPower, VoronoiStartPower);
    }

    public void HideBullet()
    {
        tip.gameObject.SetActive(false);
        core.gameObject.SetActive(false);
        body.gameObject.SetActive(false);
        trail1.SetActive(false);
        trail2.SetActive(false);
        ps.Stop();
    }

    void Update()
    {
        if (!isLerping)
            return;

        lifetime += Time.deltaTime;
        float t = Mathf.Clamp01(lifetime / VoronoiLerpDuration);

        SetVoronoiPower(
            Mathf.Lerp(VoronoiStartPower, bodyInitialVoronoiPower, t),
            Mathf.Lerp(VoronoiStartPower, coreInitialVoronoiPower, t),
            Mathf.Lerp(VoronoiStartPower, tipInitialVoronoiPower, t));

        if (t >= 1f)
            isLerping = false;
    }

    float GetInitialVoronoiPower(MeshRenderer meshRenderer)
    {
        if (meshRenderer == null || meshRenderer.sharedMaterial == null)
            return VoronoiStartPower;

        return meshRenderer.sharedMaterial.GetFloat(VoronoiPowerId);
    }

    void SetVoronoiPower(float bodyPower, float corePower, float tipPower)
    {
        SetVoronoiPower(body, bodyPower);
        SetVoronoiPower(core, corePower);
        SetVoronoiPower(tip, tipPower);
    }

    void SetVoronoiPower(MeshRenderer meshRenderer, float power)
    {

        meshRenderer.GetPropertyBlock(materialProperties);
        materialProperties.SetFloat(VoronoiPowerId, power);
        meshRenderer.SetPropertyBlock(materialProperties);
    }
}
