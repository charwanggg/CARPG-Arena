using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class WildBarrageSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Wild Barrage";

    private const int BActionCost = 2;
    private const int BStmCost = 10;
    private const int RActionCost = 1;
    private const int RStmCost = 5;
    private const int CastsBeforeReduction = 3;

    private bool subscribed;
    private int totalCasts;
    private int? nextStage = null;
    private int empowermentTurnsLeft = 0;
    private int declaredCountThisTurn = 0;

    void Awake()
    {
        subscribed = false;
    }

    private int CurrentActionCost => totalCasts >= CastsBeforeReduction ? RActionCost : BActionCost;
    private int CurrentStmCost => totalCasts >= CastsBeforeReduction ? RStmCost : BStmCost;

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
        int lockedActionCost = CurrentActionCost;
        int lockedStmCost = CurrentStmCost;
        return new WildBarrage(weaponObj, SkillToken, this, lockedStage, lockedActionCost, lockedStmCost);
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
        if (action is WildBarrage wb && wb.IsFromSkill(this))
        {
            declaredCountThisTurn++;
        }
    }

    private void OnOwnerRemoveAction(IAction action)
    {
        if (action is WildBarrage wb && wb.IsFromSkill(this))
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

    private void RegisterCast()
    {
        totalCasts++;
    }

    private class WildBarrage : IAction, SingleTarget
    {
        private readonly WildBarrageSkill skillObj;
        private readonly int actionCost;
        private readonly int stmCost;
        private int stage;

        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => actionCost;
        public int STMCost => stmCost;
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
        private float AD => weaponObj.ATK;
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
            AddHit(0.30f);
        }

        internal WildBarrage(IWeapon wObj, GameObject t, WildBarrageSkill skObj, int lockedStage, int lockedActionCost, int lockedStmCost)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
            stage = lockedStage;
            actionCost = lockedActionCost;
            stmCost = lockedStmCost;
        }

        internal bool IsFromSkill(WildBarrageSkill sk)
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

                for (int i = 0; i < _bits.Count; i++)
                {
                    yield return new WaitForSeconds(0.25f);
                    string info = "";
                    IActionBit bit = _bits[i];
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    }
                }

                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();

                int next = skillObj.NextStage(stage);
                skillObj.empowermentTurnsLeft = 1;
                skillObj.nextStage = next;
                skillObj.RegisterCast();
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public IAction Copy()
        {
            int lockedStage = skillObj.GetCurrentDeclarationStage();
            WildBarrage ret = new WildBarrage(weaponObj, Token, skillObj, lockedStage, ActionCost, STMCost);
            ret.TargetTargetable(Target);
            return ret;
        }

        public bool isInputComplete => (Target != null);
        public IInputHandler GetInputHandler()
        {
            return null;
        }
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
