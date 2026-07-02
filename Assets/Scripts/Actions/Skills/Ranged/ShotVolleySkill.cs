using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class ShotVolleySkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Shot Volley";
    void Awake()
    {

    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new ShotVolley(Weapon, SkillToken, this);
    }

    private class ShotVolley : WeaponAction, SingleTarget
    {
        private ShotVolleySkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 3;
        public override int STMCost => 25;
        public override bool IsAttack => true;
        public override int TargetRange => 3;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        private float damage => Weapon.ATK * 0.3f;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine(ActionUser.Name + " " + Name + " | " + ActionCost + "A | " + (damage * 100f).ToString("0") + "% ATK per hit");
                desc.AppendLine("Hits: 2. Range: 3. If target is within Range 3/2/1 deal 1/2/3x damage.");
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
            //Get Actor and Target Positions
            int actorX = ActionUser.BoardPosition.x;
            int actorY = ActionUser.BoardPosition.y;
            int targetX = Target.BoardPosition.x;
            int targetY = Target.BoardPosition.y;
            //Get change in x and y of characters
            int deltaX = Math.Abs(targetX - actorX);
            int deltaY = Math.Abs(targetY - actorY);
            int range = Math.Max(deltaX, deltaY);
            int damageMultiplyer = 4 - range;
            if(range <= 3)
            {
                for (int i = 0; i < 2; i++) {
                    IHitBit hb = new SingleTargetHit()
                    {
                        ActionUser = ActionUser,
                        Weapon = Weapon,
                        Damage = damage * damageMultiplyer,
                        Range = 3,
                        Target = Target
                    };
                    _bits.Add(hb);
                }
            }
            
        }
        internal ShotVolley(IWeapon wObj, GameObject t, ShotVolleySkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, Weapon));
                
                yield return new WaitForSeconds(0.25f);

                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        Weapon.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                    }
                    yield return new WaitForSeconds(0.25f);
                }

                yield return new WaitForSeconds(1f);
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }
        
        public override SimpleAction Copy()
        {
            ShotVolley ret = new ShotVolley(Weapon, Token, skillObj);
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


