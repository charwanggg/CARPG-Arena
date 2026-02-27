using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class StellarBlitzSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Stellar Blitz";
    private bool subscribed;
    private int? nextStage = null;
    private int empowermentTurnsLeft = 0;
    private int declaredCountThisTurn = 0;
    void Awake()
    {
        subscribed = false;
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        if (!subscribed)
        {
            if (weaponObj.Owner is Hero h)
            {
                h.OnTurnEnd += OnOwnerTurnEnd;
                h.OnTurnStart += OnOwnerTurnStart;
                h.OnDeclareTurn += OnOwnerDeclareTurn;
                h.OnAddAction += OnOwnerAddAction;
                h.OnRemoveAction += OnOwnerRemoveAction;
            }
            subscribed = true;
        }
        int lockedStage = GetCurrentDeclarationStage();
        return new StellarBlitz(weaponObj, SkillToken, this, lockedStage);
    }

    private int GetCurrentDeclarationStage()
    {
        int stage = nextStage ?? 1;
        int toggles = Mathf.Max(0, declaredCountThisTurn);
        for (int i = 0; i < toggles; i++)
        {
            stage = NextStage(stage);
        }
        return stage;
    }

    private int NextStage(int stage)
    {
        return (stage % 2) + 1;
    }

    private void OnOwnerTurnStart()
    {
        declaredCountThisTurn = 0;
    }

    private void OnOwnerDeclareTurn(List<IAction> _)
    {
        declaredCountThisTurn = 0;
    }

    private void OnOwnerAddAction(IAction action)
    {
        if (action is StellarBlitz sb && sb.IsFromSkill(this))
        {
            declaredCountThisTurn++;
        }
    }

    private void OnOwnerRemoveAction(IAction action)
    {
        if (action is StellarBlitz sb && sb.IsFromSkill(this))
        {
            declaredCountThisTurn = Mathf.Max(0, declaredCountThisTurn - 1);
        }
    }

        private void OnOwnerTurnEnd()
        {
            if (empowermentTurnsLeft > 0)
            {
                empowermentTurnsLeft--;
                if (empowermentTurnsLeft <= 0)
                {
                    nextStage = null;
                }
            }
        }
    private class StellarBlitz : IAction, SingleTarget
    {
        private StellarBlitzSkill skillObj;
        private int stage;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => 1;
        public int STMCost => 15;
        public int TargetRange => weaponObj.WeaponInfo.Range;
        public bool IsAttack => true;
        public string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        private float AD => weaponObj.AD;
        public ICharacter Actor { get; private set; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        
        public List<IActionBit> Bits
        {
            get
            {
                if (_bits == null)
                {
                    CreateBits();
                }
                return _bits;
            }
        }
        private void CreateBits()
        {
            _bits = new List<IActionBit>();
            LoadStageBits(stage);
        }
        private void LoadStageBits(int stage)
        {
            _bits.Clear();
            void AddHit(float mult, bool deft = false)
            {
                SingleTargetHit hb = new SingleTargetHit()
                {
                    Actor = Actor,
                    Damage = AD * mult,
                    Range = new Vector2Int(TargetRange, TargetRange),
                    Target = Target,
                };
                if (deft) hb.IsDeft = true;
                _bits.Add(hb);
            }
            switch (stage)
            {
                case 1:
                    AddHit(1.00f);
                    break;
                case 2:
                    AddHit(0.40f);
                    AddHit(0.40f);
                    AddHit(0.40f);
                    AddHit(0.40f);
                    AddHit(0.40f);
                    break;
                default:
                    AddHit(1.00f);
                    break;
            }
        }
        internal StellarBlitz(IWeapon wObj, GameObject t, StellarBlitzSkill skObj, int lockedStage)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
            stage = lockedStage;
        }

        internal bool IsFromSkill(StellarBlitzSkill sk)
        {
            return ReferenceEquals(skillObj, sk);
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(skillObj.animClip);

                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                _bits = new List<IActionBit>();
                LoadStageBits(stage);
                for (int i = 0; i < _bits.Count; i++)
                {
                    yield return new WaitForSeconds(0.25f);
                    string info = "";
                    IActionBit bit = _bits[i];
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        skillObj.HitVFX.enabled = true;
                        skillObj.HitVFX.Play();
                        skillObj.HitVFX.transform.position = ((SingleTargetHit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    }
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();

                int next = skillObj.NextStage(stage);
                skillObj.empowermentTurnsLeft = 1;
                skillObj.nextStage = next;
            }
        }

        public void TargetCharacter(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public IAction Copy()
        {
            int lockedStage = skillObj.GetCurrentDeclarationStage();
            StellarBlitz ret = new StellarBlitz(weaponObj, Token, skillObj, lockedStage);
            ret.TargetCharacter(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);

        public void HandleInput(PlayerController pc)
        {
            pc.HandleSingleTarget(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}
