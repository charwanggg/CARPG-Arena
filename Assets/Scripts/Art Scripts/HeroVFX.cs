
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
    [SerializeField] private ParticleSystem WeaponDisintegrate;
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

    [Header("Thinking")]
    [SerializeField] private TrailRenderer thinkingTrail;
    [SerializeField] private Gradient TurnGradient;
    [SerializeField] private Gradient ReactionGradient;
    [SerializeField] private float thinkingTrailRadius;
    [SerializeField] private float timePerCycle;
    [SerializeField] private Transform thinkinTrailCenter;
    [SerializeField] private AnimationCurve disappearIntensityCurve;
    [SerializeField] private float baseIntensity;
    [SerializeField] private float peakIntensity;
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
        if (isPlayingThinking)
        {
            thinkingTrailAngle += 360f / timePerCycle * Mathf.Deg2Rad * Time.deltaTime;
            Vector3 offset = new Vector3(
                Mathf.Cos(thinkingTrailAngle),
                0,
                Mathf.Sin(thinkingTrailAngle)
            ) * thinkingTrailRadius;

            thinkingTrail.transform.position = thinkinTrailCenter.position + offset;
        }
        
    }

    public void PlayWeaponDisintegrate(MeshRenderer mr)
    {
        ParticleSystem ps = Instantiate(WeaponDisintegrate);
        var shaper = ps.shape;
        shaper.shapeType = ParticleSystemShapeType.MeshRenderer;
        shaper.meshRenderer = mr;
        ps.Play();
    }

    private Hero AssignedCharacter;

    private Vector3 lastDamageOrigin; 
    public void Initialize(Hero h)
    {
        AssignedCharacter = h;
        lastDamageOrigin = AssignedCharacter.ObjectTransform.position + AssignedCharacter.ObjectTransform.forward;
        h.OnGetsHit += (a) => {lastDamageOrigin = a.DamageOrigin;};
        h.OnTurnEnd += () => {lastDamageOrigin = AssignedCharacter.ObjectTransform.position + AssignedCharacter.ObjectTransform.forward;};

        h.OnTurnPrompt += PlayThinkingTurn;
        h.OnDeclareTurn += (_) => StopThinking();

        h.OnReactionPrompt +=(_) => PlayThinkingReaction();
        h.OnDeclareReaction += (_) => StopThinking();
    }

    private bool isPlayingThinking;
    private float thinkingTrailAngle;

    public void PlayThinkingTurn()
    {
        thinkingTrail.colorGradient = TurnGradient;
        StartCoroutine(WaitBeforePlayThinking());
    }

    public void PlayThinkingReaction()
    {
        // thinkingTrail.colorGradient = ReactionGradient;
        // StartCoroutine(WaitBeforePlayThinking());
    }

    private IEnumerator WaitBeforePlayThinking()
    {
        yield return new WaitForSeconds(0.01f);
        Color hdrColor = Color.white * baseIntensity;
        thinkingTrail.material.SetColor("_Color", hdrColor);
        thinkingTrailAngle = 0f;
        thinkingTrail.gameObject.SetActive(true);
        isPlayingThinking = true;
    }

    public void StopThinking()
    {
        StartCoroutine(FlashBeforeThinkingStop());
    }

    private IEnumerator FlashBeforeThinkingStop()
    {
        float elapsed = 0f;
        float duartion = 1f;
        Material mat = thinkingTrail.material;

        while (elapsed < duartion)
        {
            float t = elapsed / duartion; 
            float intensity = baseIntensity + disappearIntensityCurve.Evaluate(t) * (peakIntensity - baseIntensity);
            float alpha = 1 - t;
            Color hdrColor = Color.white * intensity;
            hdrColor.a = alpha;
            mat.SetColor("_Color", hdrColor);
            elapsed += Time.deltaTime;
            yield return null;
        }
        isPlayingThinking = false;
        yield return new WaitForSeconds(1f);
        thinkingTrail.gameObject.SetActive(isPlayingThinking);
    }

    public void PlaySpideySense()
    {
        SpideySense.Play();
    }

    public void PlayStanceBreakVFX()
    {
        StartCoroutine(StanceBreakVFXCo());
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

    }
}
