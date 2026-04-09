using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class CrosscourtSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Crosscourt";
    void Awake()
    {

    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new Crosscourt(weaponObj, SkillToken, this);
    }

    private class Crosscourt : IAction, SingleTarget
    {
        private CrosscourtSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 25;
        public bool IsAttack => true;
        public int TargetRange => weaponObj.Range;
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
        public int ActionCost => 2;
        private float damage => weaponObj.ATK * 1.3f;
        private bool IsValidTarget(ITargetable target)
        {
            if (target == null || Actor == null) return false;

            Vector2Int actorPos = Actor.BoardPosition;
            Vector2Int targetPos = target.BoardPosition;

            if (actorPos.x == targetPos.x) return false;

            if (Mathf.Abs(actorPos.x - targetPos.x) <= 1) return false;

            if (Mathf.Abs(actorPos.y - targetPos.y) <= 3) return false;

            return true;
        }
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
            IHitBit hb = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = damage,
                Range = new Vector2Int(TargetRange, TargetRange),
                Target = Target,
                IsDeft = true
            };
            _bits.Add(hb);
        }
        internal Crosscourt(IWeapon wObj, GameObject t, CrosscourtSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));

                yield return new WaitForSeconds(0.25f);

                string info = "";
                IActionBit bit = Bits.ElementAt(0);
                bit.Resolve(out info);
                if (info == "hit")
                {
                    weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                }

                yield return new WaitForSeconds(1f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            if (IsValidTarget(target))
            {
                Target = target;
                CreateBits();
            }
            else
            {
                Debug.Log("Invalid Crosscourt target");
                Target = null;
                _bits = null;
            }
        }

        public IAction Copy()
        {
            Crosscourt ret = new Crosscourt(weaponObj, Token, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }
        public bool isInputComplete => (Target != null);
        public IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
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