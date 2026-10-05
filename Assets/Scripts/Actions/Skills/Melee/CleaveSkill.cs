using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class CleaveSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] private SkillData skillData;
    public string SkillName => skillData.DisplayName;
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Cleave(Weapon, this);
    }
    private class Cleave : WeaponAction, AxialAiming, IDamaging
    {
        public override ResourceCost BaseCost => new ResourceCost(
            ac: Weapon.xA,
            stm: 20);
        private CleaveSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
        public Vector2Int Size => new Vector2Int(Weapon.Range * 2 + 1, Weapon.Range + 1);
        public float Damage(int ind = 0) => ind == 0 ? Weapon.AD * 1.15f : 0f;
        public override Actor ActionUser { get; }
        private Vector2Int targetDirection;
        internal Vector2Int origin;
        private Vector2Int? originOverride;
        private bool hasTargetDirection;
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
        public void CreateBits()
        {
            _bits = new List<IActionBit>();
            origin = originOverride ?? ActionUser.ghost.BoardPosition;
            AOEHit cleaveHit = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
            _bits.Add(cleaveHit);

            List<Vector2Int> potential = BattleField.Instance.GetAreaOfEffect(Weapon.Range);
            Vector3 targetDirectionWorld =
                BattleField.Instance.BoardToWorldDirection(targetDirection).normalized;

            foreach (Vector2Int boardLoc in potential)
            {
                Vector3 targetDirWorld = BattleField.Instance.BoardToWorldDirection(boardLoc);
                if (Vector3.Dot(targetDirWorld, targetDirectionWorld) > 0.01)
                {
                    // Debug.Log(boardLoc +" " + targetDirectionWorld + " " + targetDirWorld + " " + Vector3.Dot(targetDirWorld, targetDirectionWorld));
                    cleaveHit.AddSpace(boardLoc + origin);
                }
            }
        }
        internal Cleave(IWeapon wObj, CleaveSkill skObj)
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
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ((Actor)ActionUser).FaceDirection(targetDirection);
                yield return new WaitForSeconds(0.75f);
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = ActionUser.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                skillObj.SlashVFX.transform.localScale = new Vector3(TargetRange, TargetRange, TargetRange);
                float rot = (BattleField.HexRotations.TryGetValue(targetDirection, out var r) ? r : 0f) + 90f;
                skillObj.SlashVFX.transform.rotation = Quaternion.Euler(0f, rot, 0f);
                // if (Weapon.InHand == 0)
                // {
                //     skillObj.SlashVFX.transform.rotation = Quaternion.Euler(0f, rot, 180f);
                // }
                // else
                // {
                //     skillObj.SlashVFX.transform.rotation = Quaternion.Euler(0f, rot, 0f);
                // }
                

                yield return new WaitForSeconds(0.15f);

                string info;
                AOEHit hb = (AOEHit) Bits.ElementAt(0);
                foreach (Vector2Int s in hb.TargetSpaces)
                {
                    hb.HitOn(s, out info);
                    if (info == "hit")
                    {
                        Weapon.TriggerHitVFX(BattleField.Instance.BoardToWorldSpace(s) + new Vector3(0, 1.4f, 0));
                    }
                }
                yield return new WaitForSeconds(0.7f);
            }
        }

        public void TargetDirection(Vector2Int dir)
        {
            if (!BattleField.AxialDirections.Contains(dir)) return;

            targetDirection = dir;
            hasTargetDirection = true;
            CreateBits();
        }

        public void SetOrigin(Vector2Int og)
        {
            originOverride = og;
            origin = og;
            _bits = null;
        }

        public override SimpleAction Copy()
        {
            Cleave ret = new Cleave(Weapon, skillObj);
            if (originOverride.HasValue) ret.SetOrigin(originOverride.Value);
            if (hasTargetDirection)
            {
                ret.TargetDirection(targetDirection);
            }
            return ret;
        }
        public override bool isInputComplete => hasTargetDirection;
        public override IInputHandler GetInputHandler()
        {
            return new CleaveInput(this);
        }
}

    private class CleaveInput : AxialDirectionInput
    {
        private Cleave skillAction;
        public CleaveInput(Cleave cleave) : base (cleave as AxialAiming)
        {
            skillAction = cleave;
        }


        public override void SetController(PlayerController c)
        {
            pc = c;
            skillAction.TargetDirection(new Vector2Int(1, 0));
            skillAction.CreateBits();

            AOEHit aoe = (AOEHit) skillAction.Bits[0];
            List<Vector2Int> offsets = new List<Vector2Int>();
            foreach (Vector2Int boardLoc in aoe.TargetSpaces)
            {
                offsets.Add(boardLoc - skillAction.origin);
            }
            pc.Indicators.ShowArea(
                AreaIndicatorId,
                offsets,
                BattleField.Instance.BoardToWorldSpace(skillAction.ActionUser.ghost.BoardPosition));
            AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
            Debug.Log("OVERRIDE CALLED");
        }
    }
}


