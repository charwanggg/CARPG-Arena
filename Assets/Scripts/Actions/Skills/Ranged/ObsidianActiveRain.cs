using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public class ObsidianActiveRain : MonoBehaviour
{
    private static readonly int GradientMultId = Shader.PropertyToID("_Gradient_Mult");
    public readonly HashSet<Vector2Int> targetedSpaces = new HashSet<Vector2Int>();

    private Actor owner;
    private float damage;
    private int roundsRemaining;
    private bool isActive;
    private DuelManager duelManager;
    private readonly List<Material> indicatorMaterials = new List<Material>();

    [SerializeField] public ParticleSystem RainEffect;
    [SerializeField] private ParticleSystem spawnEffect;
    [SerializeField] public VisualEffect explosionVFX;
    
    [SerializeField] private GameObject AOEIndicator;

    [SerializeField] private AnimationCurve openFadeInCurve;
    [SerializeField] private AnimationCurve closeFadeOutCurve;
    
    
    public void Initialize(Actor owner, float damage, Vector2Int center,
        int radius, int duration)
    {
        Vector3 position = BattleField.Instance.BoardToWorldSpace(center);
        this.transform.position = position;
        Begin(owner, damage, center, radius, duration);
    }

    private void Begin(Actor rainOwner, float rainDamage, Vector2Int center,
        int radius, int duration)
    {
        owner = rainOwner;
        damage = rainDamage;
        roundsRemaining = duration;

        foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(radius))
        {
            Vector2Int space = center + offset;
            if (BattleField.Instance.WithinBounds(space))
            {
                targetedSpaces.Add(space);
            }
        }

        duelManager = DuelManager.Instance;
        isActive = true;
        duelManager.OnTurnStarted += TryDealDamage;
        duelManager.OnRoundEnd += TickDuration;

        StartCoroutine(OpenIndicator());
    }

    private void TryDealDamage(Actor actor)
    {
        if (!isActive || actor.TeamID == owner.TeamID
            || !targetedSpaces.Contains(actor.BoardPosition))
        {
            Debug.Log("NOPE");
            return;
        }

        duelManager.AddTurnStartResolvable(new RainDamage(actor, this));
    }

    private void TickDuration()
    {
        roundsRemaining--;
        if (roundsRemaining <= 0)
        {
            End();
        }
    }

    private void End()
    {
        Unsubscribe();
        StartCoroutine(EndEffect());
    }

    private IEnumerator OpenIndicator()
    {
        indicatorMaterials.Clear();
        foreach (MeshRenderer meshRenderer in AOEIndicator.GetComponentsInChildren<MeshRenderer>(true))
        {
            indicatorMaterials.Add(meshRenderer.material);
        }

        float elapsed = 0f;
        float duration = 1f;

        float endValue = indicatorMaterials[0].GetFloat(GradientMultId);
        float startValue = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            t = openFadeInCurve.Evaluate(t);
            foreach (Material indicatorMaterial in indicatorMaterials)
            {
                indicatorMaterial.SetFloat(GradientMultId, Mathf.Lerp(startValue, endValue, t));
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

    }

    private IEnumerator EndEffect()
    {

        float duration = 1f;
        float elapsed = 0f;

        float startValue = indicatorMaterials[0].GetFloat(GradientMultId);
        float endValue = 0f;
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float gradientMultiplier = closeFadeOutCurve.Evaluate(t);
            foreach (Material indicatorMaterial in indicatorMaterials)
            {
                indicatorMaterial.SetFloat(GradientMultId, Mathf.Lerp(startValue, endValue, t));
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        Destroy(gameObject);
    }


    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (!isActive) return;

        isActive = false;
        if (duelManager != null)
        {
            duelManager.OnTurnStarted -= TryDealDamage;
            duelManager.OnRoundEnd -= TickDuration;
        }
    }

    private class RainDamage : IResolvable, SpecialCameraRule
    {
        public List<Vector3> CriticalLocations
        {
            get
            {
                List<Vector3> ret = new List<Vector3>();
                ret.Add(actor.ObjectTransform.position);

                foreach (Vector2Int boardPos in oar.targetedSpaces)
                {
                    ret.Add(BattleField.Instance.BoardToWorldSpace(boardPos));
                }
                return ret;
            }
        }
        private Actor actor;
        public Actor target;
        private readonly float damage;
        private ObsidianActiveRain oar;
        internal RainDamage(Actor target, ObsidianActiveRain obsidianActiveRain)
        {
            this.target = target;
            oar = obsidianActiveRain;
            this.actor = oar.owner;
            this.damage = oar.damage;
            
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.5f);
                oar.RainEffect.Play();

                yield return new WaitForSeconds(0.3f);
        
                //explosion.transform.position = target.ObjectTransform.position;
                oar.explosionVFX.Play();
                if (target != null && !target.IsDead)
                {
                    
                    target.TakeDamageMitigated(damage);
                }
                yield return new WaitForSeconds(0.8f);
            }
        }
    }
}
