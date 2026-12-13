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
    [SerializeField] public GameObject SkillToken;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => "Stellar Blitz";
    private bool subscribed;
    private int? nextStage = null;
    private int empowermentTurnsLeft = 0;
    private int declaredCountThisTurn = 0;
    void Awake()
    {
        subscribed = false;
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        if (!subscribed)
        {
            if (Weapon.Owner is Hero h)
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
        return new StellarBlitz(Weapon, SkillToken, this, lockedStage);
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

    private void OnOwnerDeclareTurn(List<SimpleAction> _)
    {
        declaredCountThisTurn = 0;
    }

    private void OnOwnerAddAction(SimpleAction action)
    {
        if (action is StellarBlitz sb && sb.IsFromSkill(this))
        {
            declaredCountThisTurn++;
        }
    }

    private void OnOwnerRemoveAction(SimpleAction action)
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
    private class StellarBlitz : SkillAction, SingleTarget, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SingleTargetCodec.Instance;
        private StellarBlitzSkill skillObj;
        private int stage;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 15);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public float Damage(int ind = 0)
        {
            if (ind != 0) return 0f;

            float multiplier = stage == 2 ? 0.4f : 1f;
            return Weapon.AD * multiplier;
        }
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        public override List<IActionBit> Bits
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
                    ActionUser = ActionUser,
                    Weapon = Weapon,
                    Damage = Damage(),
                    Range = TargetRange,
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
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
            stage = lockedStage;
        }

        internal bool IsFromSkill(StellarBlitzSkill sk)
        {
            return ReferenceEquals(skillObj, sk);
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);

                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                // _bits = new List<IActionBit>();
                // LoadStageBits(stage);
                for (int i = 0; i < _bits.Count; i++)
                {
                    yield return new WaitForSeconds(0.25f);
                    string info = "";
                    IActionBit bit = _bits[i];
                    bit.Resolve(out info);
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                //skillObj.HitVFX.Stop();

                int next = skillObj.NextStage(stage);
                skillObj.empowermentTurnsLeft = 1;
                skillObj.nextStage = next;
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            int lockedStage = skillObj.GetCurrentDeclarationStage();
            StellarBlitz ret = new StellarBlitz(Weapon, Token, skillObj, lockedStage);
            ret.TargetTargetable(Target);
            return ret;
        }
        public override bool isInputComplete => (Target != null);

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
}
}


