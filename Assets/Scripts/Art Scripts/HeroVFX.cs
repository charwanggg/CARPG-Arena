
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.VFX;

public class HeroVFX : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer modelRenderer;
    [SerializeField] private GameObject parent;
    [SerializeField] private MeshRenderer baseRenderer;
    [SerializeField] private BlockVFX blockVFX;
    [SerializeField] private VisualEffect SpideySense;
    [Header("Stance Break")]
    [SerializeField] private ParticleSystem shatter;
    [SerializeField] private VisualEffect breakExplosion;
    [Header("Parry")]
    [SerializeField] private VisualEffect parryVFX;
    [SerializeField] private GameObject parrySparks;

    [Header("Death")]
    [SerializeField] private GameObject TeamTokenRing;
    [SerializeField] private ParticleSystem deathParticles;

    public DashParticles dashParticles;
    public StunParticles StunnedParticles;
    private float dissolveRate;
    private float dissolveInterval = 0.025f;
    //private Material[] materials;
    private List<SkinnedMeshRenderer> skinRenderers;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //materials = modelRenderer.materials;
        var shaper = deathParticles.shape;
        shaper.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer;
        shaper.skinnedMeshRenderer = modelRenderer;
        skinRenderers = parent.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
    }

    // Update is called once per frame
    void Update()
    {
        // if (Input.GetKeyUp(KeyCode.N))
        // {
        //     PlayParryVFX();
        // }

        
    }

    private Hero AssignedCharacter;

    private Vector3 lastDamageOrigin; 
    public void Initialize(Hero h)
    {
        AssignedCharacter = h;
        lastDamageOrigin = AssignedCharacter.ObjectTransform.position + AssignedCharacter.ObjectTransform.forward;
        h.OnGetsHit += (a) => {lastDamageOrigin = a.DamageOrigin;};
        h.OnTurnEnd += () => {lastDamageOrigin = AssignedCharacter.ObjectTransform.position + AssignedCharacter.ObjectTransform.forward;};
    }

    public void PlayStanceBreakVFX()
    {
        StartCoroutine(StanceBreakVFXCo());
    }

    public void PlaySpideySense()
    {
        SpideySense.Play();
    }

    private IEnumerator StanceBreakVFXCo()
    {
        shatter.transform.position = AssignedCharacter.GetModelCenter();
        breakExplosion.transform.position = AssignedCharacter.GetModelCenter();
        shatter.Play();
        yield return new WaitForSecondsRealtime(0.7f);
        breakExplosion.Play();
        
        
    }
    public void PlayParryVFX(Actor attacker)
    {
        GameObject sparks = Instantiate(parrySparks);
        sparks.transform.position = AssignedCharacter.GetProjectileSpawnPoint(attacker.ObjectTransform.position);
        //sparks.transform.forward = attacker.ObjectTransform.position - assignedChar.ObjectTransform.position;
        sparks.transform.rotation = Quaternion.LookRotation(AssignedCharacter.ObjectTransform.position - attacker.ObjectTransform.position);
        parryVFX.Play();
    }
    public void PlayBlockVFX(Actor attacker)
    {
        BlockVFX bvfx = Instantiate(blockVFX);
        bvfx.transform.position = AssignedCharacter.ObjectTransform.position + Vector3.up * 1.5f;
        Vector3 face = attacker.ObjectTransform.position - AssignedCharacter.ObjectTransform.position;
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

        while (currAmount < 1f) {
            currAmount += dissolveRate;
            
            Material[] mats = baseRenderer.materials;
            foreach (Material mat in mats)
            {
                mat.SetFloat("_DissolveAmount", currAmount);
            }

            if (currAmount < 0.5f)
            {
                TeamTokenRing.SetActive(false);
            } 

            foreach (SkinnedMeshRenderer skr in skinRenderers)
            {
                mats = skr.materials;
                foreach (Material mat in mats)
                {
                    mat.SetFloat("_DissolveAmount", currAmount);
                }
            }
            
            yield return new WaitForSeconds(dissolveInterval);
        }
        // if (materials.Length > 0)
        // {
            
        // }
    }
}
