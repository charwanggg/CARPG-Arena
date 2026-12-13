using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class DeceptiveBoomerangSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    public string SkillName => skillData.DisplayName;
    void Awake()
    {
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new DeceptiveBoomerang(Weapon, this);
    }
    
    private class DeceptiveBoomerang : SkillAction, SingleTarget, IDamaging, IActionCandidateSource
    {
        public override IChoiceCodec ChoiceCodec => DeceptiveBoomerangCodec.Instance;

        private DeceptiveBoomerangSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: Weapon.xA, stm: 25);
        public override bool IsAttack => true;
        public override int TargetRange => 5;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public float Damage(int ind = 0)
        {
            return ind switch
            {
                0 => Weapon.AD * 1.25f,
                1 => Weapon.ATK * 0.4f,
                _ => 0f,
            };
        }
        public int Mode;
        public override Actor ActionUser { get; }
        public ITargetable Target { get; private set; }
        private List<IActionBit> _bits;
        public override string Description => SkillData.ParseDescriptionAction(this, skillObj.skillData);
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
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(1),
                TrueStrike = 1f,
                Range = TargetRange,
                Target = Target
            };

            IHitBit hbHighDamage = new SingleTargetHit()
            {
                ActionUser = ActionUser,
                Weapon = Weapon,
                Damage = Damage(0),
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
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FaceTransform(Target.ObjectTransform);

                yield return new WaitForSeconds(0.5f);
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.GetModelCenter();

                Vector3 targetPos = Target.GetModelCenter();
                Vector3 startPos = ActionUser.GetModelCenter();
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

        public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            if (actor == null || BattleField.Instance == null) yield break;

            foreach (ITargetable target in ActionCandidateGenerator.EnumerateTargets(
                         actor,
                         actor.ghost.BoardPosition,
                         TargetRange,
                         ((SingleTarget)this).TargetType))
            {
                for (int mode = 0; mode <= 1; mode++)
                {
                    DeceptiveBoomerang candidate = (DeceptiveBoomerang)Copy();
                    candidate.Mode = mode;
                    candidate.TargetTargetable(target);
                    if (candidate.isInputComplete)
                    {
                        yield return candidate;
                    }
                }
            }
        }

        public override SimpleAction Copy()
        {
            DeceptiveBoomerang ret = new DeceptiveBoomerang(Weapon, skillObj);
            ret.Mode = Mode;
            if (Target != null)
            {
                ret.TargetTargetable(Target);
            }
            return ret;
        }

        public override bool isInputComplete => (Target != null);
        public override IInputHandler GetInputHandler()
        {
            return new DeceptiveBoomerangInput(this);
        }
}

    private sealed class DeceptiveBoomerangCodec : IChoiceCodec
    {
        public static readonly DeceptiveBoomerangCodec Instance = new DeceptiveBoomerangCodec();

        public void Write(SimpleAction action, BinaryWriter writer)
        {
            if (action is not DeceptiveBoomerang boomerang || !boomerang.isInputComplete ||
                boomerang.Mode is < 0 or > 1)
                throw new InvalidDataException("Invalid Deceptive Boomerang choice");

            writer.Write((byte)boomerang.Mode);
            SingleTargetCodec.Instance.Write(boomerang, writer);
        }

        public void ReadInto(SimpleAction action, BinaryReader reader)
        {
            if (action is not DeceptiveBoomerang boomerang)
                throw new InvalidDataException("Deceptive Boomerang choice requires its skill action");

            byte mode = reader.ReadByte();
            if (mode > 1)
                throw new InvalidDataException("Invalid Deceptive Boomerang mode");

            // Setting the target builds the hits using the selected mode.
            boomerang.Mode = mode;
            SingleTargetCodec.Instance.ReadInto(boomerang, reader);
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
            ITargetable t = TargetBasedOnMode(pos);
            if (t != null)
            {
                pc.Indicators.ShowTarget(TargetIndicatorId, t.BoardPosition);
                pc.Indicators.SetTargetPressed(TargetIndicatorId, true);
            }
            
        }
        public override void OnMouseUp(Vector2 pos)
        {
            ITargetable t = TargetBasedOnMode(pos);
            DeceptiveBoomerang toAdd = (DeceptiveBoomerang) skillAction.Copy();
            toAdd.Mode = 0;
            toAdd.TargetTargetable(t);
            pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
            if (toAdd.isInputComplete) pc.AddAction(toAdd);
        }

        public override void OnAltUp(Vector2 pos)
        {
            ITargetable t = TargetBasedOnMode(pos);
            DeceptiveBoomerang toAdd = (DeceptiveBoomerang) skillAction.Copy();
            toAdd.Mode = 1;
            toAdd.TargetTargetable(t);
            pc.Indicators.SetTargetPressed(TargetIndicatorId, false);
            if (toAdd.isInputComplete) pc.AddAction(toAdd);
        }        
    }
}


