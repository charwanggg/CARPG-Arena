using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class DeceptiveBoomerangSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public Canvas CustomUICanvas;
    public string SkillName => "Deceptive Boomerang";
    void Awake()
    {
        CustomUICanvas.enabled = false;
    }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new DeceptiveBoomerang(weaponObj, this);
    }
    
    private class DeceptiveBoomerang : SimpleAction, SingleTarget
    {
        private DeceptiveBoomerangSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 25;
        public override int TargetRange => 5;
        public override bool IsAttack => true;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("You throw your weapon like a Boomerang in Range 5. There are 2 hits to this attack. A Strong Hit that refunds 1 Focus to the target if Blocked or Parry. A Precise Hit with 100% True Strike. You may choose:");
                desc.AppendLine("- Forward: Perform the Strong Hit then the Precise Hit");
                desc.AppendLine("- Reverse: Perform the Precise Hit then the Strong Hit");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        private float highDamage => weaponObj.AD * 1.25f;
        private float trueDamage => weaponObj.AD * 0.5f; 
        public override IActor Actor { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public int Mode = 0;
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
            IHitBit hbTrueDamage = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = trueDamage,
                TrueStrike = 1f,
                Range = TargetRange,
                Target = Target
            };

            IHitBit hbHighDamage = new SingleTargetHit()
            {
                Actor = Actor,
                Damage = highDamage,
                Range = TargetRange,
                Target = Target
            };
            if (Mode == 0)
            {
                _bits.Add(hbHighDamage);
                _bits.Add(hbTrueDamage);
            }
            else
            {
                _bits.Add(hbTrueDamage);
                _bits.Add(hbHighDamage);
            }        
        }
        internal DeceptiveBoomerang(IWeapon wObj, DeceptiveBoomerangSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                Actor.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(0.8f);
                skillObj.SlashVFX.enabled = true;
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                Vector3 targetPos = Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                Vector3 startPos = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                float overshootDistance = 3.5f;
                Vector3 dir = (targetPos - startPos).normalized;
                Vector3 overshootPos = targetPos + dir * overshootDistance;
                float goDuration = 1f;
                float returnDuration = 1f;

                bool passedTarget = false;
                bool passedTarget2 = false;
                float t = 0f;
                Vector3 prevPos = startPos;

                // Move forward
                while (t < 1f)
                {
                    t += Time.deltaTime / goDuration;
                    Vector3 currentPos = Vector3.Lerp(startPos, overshootPos, t);
                    skillObj.SlashVFX.transform.position = currentPos;

                    if (!passedTarget)
                    {
                        // Project positions onto movement direction
                        float prevDot = Vector3.Dot(prevPos - targetPos, dir);
                        float currDot = Vector3.Dot(currentPos - targetPos, dir);

                        // Sign change => crossed target
                        if (prevDot < 0f && currDot >= 0f)
                        {
                            passedTarget = true;
                            string info = "";
                            IActionBit bit = Bits.ElementAt(0);
                            // ((HitBit)bit).Damage = damage;
                            bit.Resolve(out info);
                            if (info == "hit")
                            {
                                weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                            }
                        }
                    }

                    prevPos = currentPos;
                    yield return null;
                }

                // Move back
                t = 0f;
                while (t < 1f)
                {
                    t += Time.deltaTime / returnDuration;
                    Vector3 currentPos = Vector3.Lerp(overshootPos, startPos, t);
                    skillObj.SlashVFX.transform.position = currentPos;

                    if (!passedTarget2)
                    {
                        float prevDot = Vector3.Dot(prevPos - targetPos, dir);
                        float currDot = Vector3.Dot(currentPos - targetPos, dir);

                        if (prevDot > 0f && currDot <= 0f)
                        {
                            passedTarget2 = true;
                            string info = "";
                            IActionBit bit = Bits.ElementAt(1);
                            // ((HitBit)bit).Damage = damage;
                            bit.Resolve(out info);
                            if (info == "hit")
                            {
                                weaponObj.TriggerHitVFX(Target.ObjectTransform.position + new Vector3(0, 1.4f, 0));
                            }
                        }
                    }

                    prevPos = currentPos;
                    yield return null;
                }
            }
        }

        public void TargetTargetable(ITargetable target)
        {
            Target = target;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            DeceptiveBoomerang ret = new DeceptiveBoomerang(weaponObj, skillObj);
            ret.TargetTargetable(Target);
            return ret;
        }

        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new DeceptiveBoomerangInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }

    private class DeceptiveBoomerangInput : SingleTargetInput
    {
        private DeceptiveBoomerang skillAction;
        public DeceptiveBoomerangInput(DeceptiveBoomerang deceptiveBoomerang) : base (deceptiveBoomerang as SingleTarget)
        {
            skillAction = deceptiveBoomerang;
        }

        public override void OnAltDown(Vector2 pos)
        {
            TargetIndicator.Show(); 
            ITargetable t = TargetBasedOnMode(pos);
            if (t != null)
            {
                TargetIndicator.MoveIndicator(BattleField.Instance.BoardToWorldSpace(t.BoardPosition));
            }
        }
        public override void OnMouseUp(Vector2 pos)
        {
            ITargetable t = TargetBasedOnMode(pos);
            DeceptiveBoomerang toAdd = (DeceptiveBoomerang) skillAction.Copy();
            toAdd.Mode = 0;
            toAdd.TargetTargetable(t);
            TargetIndicator.Up();
            pc.AddAction(toAdd);
        }

        public override void OnAltUp(Vector2 pos)
        {
            ITargetable t = TargetBasedOnMode(pos);
            DeceptiveBoomerang toAdd = (DeceptiveBoomerang) skillAction.Copy();
            toAdd.Mode = 1;
            toAdd.TargetTargetable(t);
            TargetIndicator.Up();
            pc.AddAction(toAdd);
        }        
    }
}

