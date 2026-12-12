using System;
using System.Text;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System.Linq;
using UnityEngine.VFX;

public class BasicWeapon : MonoBehaviour, IWeapon
{
    public Actor Owner { get; private set; }
    [SerializeField] private WeaponData weaponData;
    // [SerializeField] private bool isFloatingWeapon;
    // [SerializeField] private float heightAmp;
    public WeaponData WeaponInfo => weaponData;
    private int? currentAmmo;
    public int CurrentAmmo => currentAmmo ?? weaponData.magazineSize;
    public event Action OnAmmoChanged;
    public void ConsumeAmmo(int amt)
    {
        if (amt < 0) throw new ArgumentOutOfRangeException(nameof(amt));
        if (weaponData.magazineSize == 0) return;
        if (amt > CurrentAmmo) throw new InvalidOperationException("Insufficient ammo.");
        SetAmmo(CurrentAmmo - amt);
    }
    public void Reload() => SetAmmo(weaponData.magazineSize);
    private void SetAmmo(int rounds)
    {
        if (CurrentAmmo == rounds) return;
        currentAmmo = rounds;
        OnAmmoChanged?.Invoke();
    }

    [SerializeField] private GameObject HitVFXPrefab;
    [SerializeField] private WeaponAttack basicAttack;
    [SerializeField] private MeshRenderer primaryRenderer;
    public WeaponAttack BasicAttack => basicAttack;
    //public TrailRenderer weaponTrail;
    // [SerializeField] private List<GameObject> skillObjects;
    // [SerializeField] private List<GameObject> reactionSkillObjects;
    private List<ISkillObj> _skillObjs = new List<ISkillObj>();
    public IReadOnlyList<ISkillObj> SkillObjs => _skillObjs;
    private List<IReactionSkillObj> _reactionSkillObjs = new List<IReactionSkillObj>();
    public IReadOnlyList<IReactionSkillObj> ReactionSkillObjs => _reactionSkillObjs;
    [SerializeField] private Transform objectTransform;
    [SerializeField] private List<GameObject> ForceSkillList;
    private WeaponFollow weaponFollow;
    internal bool UsesBuildSkills { private get; set; }

    void Awake()
    {
        weaponFollow = GetComponentInChildren<WeaponFollow>();
        if (UsesBuildSkills) return;
        foreach (GameObject g in ForceSkillList)
        {
            AddSkill(Instantiate(g));
        }
    }

    public int BD => weaponData.BD;
    public int AD
    {
        get
        {
            if (Owner == null) return BD;

            int handsOn = Owner.Hands == null ? 0 : Owner.GetHandsOnWeapon(this);
            return CalculateAD(Owner.GetStat(ScalingStat), handsOn);
        }
    }

    public int xA => weaponData.baActionCount;
    public int ATK => Owner == null ? BD : CalculateATK(Owner.GetStat(ScalingStat));
    public string WeaponName => weaponData.name;
    public int Range
    {
        get
        {
            int baseRange = 1;
            switch (weaponData.weaponType)
            {
                case (WeaponType.Melee): baseRange = 1; break;
                case (WeaponType.Ranged): baseRange = 6; break;
                case (WeaponType.Magic): baseRange = 3; break;
            }
            int bonusRange = 0;
            if (ContainsAttribute(Attribute.Reach))
            {
                bonusRange += 1;
            }
            if (ContainsAttribute(Attribute.Reach2))
            {
                bonusRange += 2;
            }
            return baseRange + bonusRange;
        }
    }
    public float ScalingFactor => weaponData.scalingFactor;
    public Stat ScalingStat => weaponData.scalingStat;
    public float BlockNegation => CalculateBlockNegation(Owner.BaseDamageNegation);
    public int ParryReduction => weaponData.parryRed;

    public (int AD, int ATK, float BlockNegation) GetHuskPreviewStats(ActorStats stats, int handsOn)
    {
        if (stats == null)
            return (BD, BD, weaponData.blockNeg);

        int scalingStatValue = stats.Get(ScalingStat);
        float huskBaseDamageNegation = stats.DFS;
        return (CalculateAD(scalingStatValue, handsOn), CalculateATK(scalingStatValue),
            CalculateBlockNegation(huskBaseDamageNegation));
    }

    private int CalculateAD(int scalingStatValue, int handsOn)
    {
        float attackDamage = BD + ScalingFactor * scalingStatValue;
        if (handsOn == 2 && ContainsAttribute(Attribute.Versatile))
            attackDamage += 0.5f * scalingStatValue;

        return (int)attackDamage;
    }

    private int CalculateATK(int scalingStatValue)
    {
        if (ContainsAttribute(Attribute.Dynamic))
            return (int)(BD + scalingStatValue * 1.5f);

        return BD + scalingStatValue;
    }

    private float CalculateBlockNegation(float baseDamageNegation) => weaponData.blockNeg + 0.01f * baseDamageNegation;

    public int MaxSkillsKnown
    {
        get
        {
            int baseCount = 2;
            if (ContainsAttribute(Attribute.Skilled))
            {
                baseCount += 1;
            }
            if (ContainsAttribute(Attribute.Complex))
            {
                baseCount += 1;
            }
            return baseCount;
        }
    }

    public int SkillsKnown => _skillObjs.Count(skill => skill is not ISpellObj) + _reactionSkillObjs.Count;
    public int SpellSlots {
        get
        {
            int ret = 0;
            if (weaponData.weaponType == WeaponType.Magic) {
                ret++;
            }
            if (ContainsAttribute(Attribute.Arcane))
            {
                ret++;
            }
            return ret;
        }
    }
    public int MaxHands
    {
        get
        {
            if (ContainsAttribute(Attribute.Versatile) || ContainsAttribute(Attribute.Complex))
            {
                return 2;
            }
            return 1; 
        }
    }

    public int RequiredHands
    {
        get
        {
            if (ContainsAttribute(Attribute.Complex))
            {
                return 2;
            }
            return 1;
        }
    }
    public Transform ObjectTransform => objectTransform;
    private List<Buff> currentWeaponBuffs;
    public void FollowHand(Transform hand, int handID)
    {
        gameObject.SetActive(true);
        weaponFollow.Initialize(Owner.ObjectTransform, hand, handID);
    }

    public void EquipTo(Actor a)
    {
        bool wasAlreadyEquipped = gameObject.activeSelf && ReferenceEquals(Owner, a);
        Owner = a;
        
        if (wasAlreadyEquipped || a is not Hero hero)
        {
            return;
        }

        currentWeaponBuffs = new List<Buff>();
        if (ContainsAttribute(Attribute.Light))
        {
            Buff buff = new LightBuff(this);
            currentWeaponBuffs.Add(buff);
            hero.ReceiveBuff(buff);
        }
    }

    public void GhostEquip(Ghost ghost)
    {
        if (ghost == null || !ContainsAttribute(Attribute.Light))
        {
            return;
        }

        foreach (Buff buff in ghost.Buffs)
        {
            if (buff is LightBuff lightBuff && ReferenceEquals(lightBuff.SourceWeapon, this))
            {
                return;
            }
        }

        ghost.ReceiveBuff(new LightBuff(this));
    }

    public void GhostUnequip(Ghost ghost)
    {
        if (ghost == null)
        {
            return;
        }

        for (int i = ghost.Buffs.Count - 1; i >= 0; i--)
        {
            if (ghost.Buffs[i] is LightBuff lightBuff &&
                ReferenceEquals(lightBuff.SourceWeapon, this))
            {
                ghost.RemoveBuff(lightBuff);
            }
        }
    }

    public void Unequip()
    {
        this.gameObject.SetActive(false);
        if (currentWeaponBuffs != null)
        {
            foreach (Buff b in currentWeaponBuffs)
            {
                Owner.RemoveBuff(b);
            }
            currentWeaponBuffs.Clear();
        }
        
        Owner.VFXController.PlayWeaponDisintegrate(primaryRenderer);
        
    }
    void Update()
    {

    }
    public void AssignPlayer(Actor p)
    {
        Owner = p;
    }
    public void AddSkill(GameObject g)
    {
        ISkillObj skObj;
        IReactionSkillObj rskObj;
        if (g.TryGetComponent<ISkillObj>(out skObj))
        {
            if (skObj is ISpellObj)
            {
                if (_skillObjs.Count(skill => skill is ISpellObj) >= SpellSlots) return;
            }
            else if (SkillsKnown >= MaxSkillsKnown) return;

            g.transform.parent = this.transform;
            _skillObjs.Add(skObj);
        } 
        else if (g.TryGetComponent<IReactionSkillObj>(out rskObj))
        {
            if (SkillsKnown >= MaxSkillsKnown) return;
            g.transform.parent = this.transform;
            _reactionSkillObjs.Add(rskObj);
        }
    }

    public SimpleAction GetAction(int i)
    {
        if (i == 0)
        {
            WeaponAction ret = new BasicAttack(this, basicAttack);
            return ret;
        }
        else
        {
            WeaponAction ret = SkillObjs[i-1].GetSkillAction(this) as WeaponAction;
            return ret;
        }
    }

    public List<SimpleAction> GetAllActions()
    {
        List<SimpleAction> actions = new List<SimpleAction>(_skillObjs.Count + 1);
        actions.Add(GetAction(0));

        for (int i = 1; i <= _skillObjs.Count; i++)
        {
            actions.Add(GetAction(i));
        }

        return actions;
    }

    public Reaction GetReaction(int i)
    {
        Reaction reaction;
        if (i == 0)
        {
            reaction = new BlockReaction(Owner, this);
        }
        else if (i == 1)
        {
            reaction = new DodgeReaction(Owner);
        }
        else if (i == 2)
        {
            if (ContainsAttribute(Attribute.Counter))
            {
                reaction = new CounterParryReaction(Owner, this);
            } 
            else
            {
                reaction = new ParryReaction(Owner, this);
            }
        }
        else
        {
            reaction = ReactionSkillObjs.ElementAt(i - 3).GetSkillReaction(this);
        }
        if (reaction != null)
        {
            reaction.SourceWeapon = this;
            reaction.SourceActionIndex = i;
        }
        return reaction;
    }
    
    public void TriggerHitVFX(Vector3 pos)
    {
        Instantiate(HitVFXPrefab, pos, Quaternion.identity);
    }

    public bool ContainsAttribute(Attribute attr)
    {
        return weaponData.WeaponAttributes.Contains(attr);
    }
    

    internal class LightBuff : Buff
    {
        public IWeapon SourceWeapon { get; }

        public override bool isType(BuffType t)
        {
            return t == BuffType.MoveSpeedInt;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.MoveSpeedInt)
            {
                return 1f;
            }
            else return 0f;
        }
        public LightBuff(IWeapon weapon)
        {
            Name = null;
            SourceWeapon = weapon;
        }
    }

    private class HeavyBuff : Buff
    {
        public override bool IsBuff => false;
        public override bool isType(BuffType t)
        {
            return t == BuffType.MoveSpeedPercent;
        }
        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.MoveSpeedPercent)
            {
                return 0.5f;
            }
            else return 0f;
        }
        private Actor affectedCharacter;
        private IWeapon sourceWeapon;
        public HeavyBuff(IWeapon weapon)
        {
            Name = null;
            sourceWeapon = weapon;
        }
        public override void OnApply(Actor c)
        {
            affectedCharacter = c;
        }
        public override void OnRemove()
        {
            if (affectedCharacter is Hero h)
            {
                h.Hands.TryGetValue(sourceWeapon, out int hands);
                affectedCharacter.ReceiveBuff(this);
            }
        }   
    }
}

