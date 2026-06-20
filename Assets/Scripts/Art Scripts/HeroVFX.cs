
using System.Collections;
using UnityEngine;

public class HeroVFX : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    [SerializeField] private ParticleSystem deathParticles;
    [SerializeField] private BlockVFX blockVFX;
    public DashParticles dashParticles;
    public StunParticles stanceBreakParticles;
    private float dissolveRate;
    private float dissolveInterval = 0.025f;
    private Material[] materials;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        materials = modelRenderer.materials;
        var shaper = deathParticles.shape;
        shaper.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
        shaper.skinnedMeshRenderer = modelRenderer;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void PlayBlockVFX(Actor assignedChar, Actor attacker)
    {
        BlockVFX bvfx = Instantiate(blockVFX);
        bvfx.transform.position = assignedChar.ObjectTransform.position + Vector3.up * 1.5f;
        Vector3 face = attacker.ObjectTransform.position - assignedChar.ObjectTransform.position;
        bvfx.transform.forward = face;
        bvfx.Play();
    }

    public void Dissolve(float duration)
    {
        StartCoroutine(DissolveCoroutine(duration));    
    }

    public IEnumerator DissolveCoroutine(float duration)
    {
        dissolveRate = 1 / (duration / dissolveInterval);
        deathParticles.Play();
        float currAmount = 0f;
        if (materials.Length > 0)
        {
            while (currAmount < 1f) {
                currAmount += dissolveRate;
                foreach (Material mat in materials)
                {
                    mat.SetFloat("_DissolveAmount", currAmount);
                }
                yield return new WaitForSeconds(dissolveInterval);
            }
        }
    }
}
