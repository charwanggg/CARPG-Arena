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
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Cleave";
    void Awake()
    {
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new Cleave(weaponObj, this);
    }
    private class Cleave : IAction, CardinalAiming, Originate, RectangleAOE
    {
        private CleaveSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => weaponObj.WeaponInfo.baActionCount;
        public int STMCost => 20;
        private float damage => weaponObj.AD * 1.15f;
        public int TargetRange => weaponObj.Range;
        public bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(weaponObj.Range * 2 + 1, weaponObj.Range + 1);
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
        public ICharacter Actor { get; private set; }
        private Vector2Int targetDirection;
        private Vector2Int origin;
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
            AOEHit cleaveHit = new AOEHit()
            {
                Actor = this.Actor,
                Damage = damage,
            };
            _bits.Add(cleaveHit);

            for (int dx = -TargetRange; dx <= TargetRange; dx++)
            {
                for (int dy = -TargetRange; dy <= TargetRange; dy++)
                {
                    Vector2Int p = origin + new Vector2Int(dx, dy);
                    if (!BattleField.Instance.WithinBounds(p)) continue;
                    if (Vector2.Dot(p - origin, targetDirection) <= 0) continue;

                    cleaveHit.AddSpace(p);
                }
            }
            
        }
        internal Cleave(IWeapon wObj, CleaveSkill skObj)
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
                yield return new WaitForSeconds(0.83f);
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                skillObj.SlashVFX.transform.localScale = new Vector3(TargetRange, TargetRange, TargetRange);
                float rot = 0f;
                if (targetDirection == new Vector2Int(0, 1))
                    rot = 90f;
                else if (targetDirection == new Vector2Int(1, 0))
                    rot = 0f;
                else if (targetDirection == new Vector2Int(0, -1))
                    rot = 270f;
                else if (targetDirection == new Vector2Int(-1, 0))
                    rot = 180f;
                
                if (weaponObj.InHand == 0)
                {
                    skillObj.SlashVFX.transform.rotation = Quaternion.Euler(0f, rot, 180f);
                }
                else
                {
                    skillObj.SlashVFX.transform.rotation = Quaternion.Euler(0f, rot, 0f);
                }
                

                yield return new WaitForSeconds(0.15f);

                string info;
                AOEHit hb = (AOEHit) Bits.ElementAt(0);
                foreach (Vector2Int s in hb.TargetSpaces)
                {
                    hb.HitOn(s, out info);
                    if (info == "hit")
                    {
                        weaponObj.TriggerHitVFX(BattleField.BoardToWorldSpace(s) + new Vector3(0, 1.4f, 0));
                    }
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        public void TargetDirection(Vector2Int dir)
        {
            targetDirection = dir;
            CreateBits();
        }

        public void SetOrigin(Vector2Int og)
        {
            origin = og;
            CreateBits();
        }

        public IAction Copy()
        {
            Cleave ret = new Cleave(weaponObj, skillObj);
            ret.TargetDirection(targetDirection);
            ret.SetOrigin(this.origin);
            return ret;
        }
        public bool isInputComplete => (targetDirection != null);
        public IInputHandler GetInputHandler()
        {
            return null;
        }
        public void HandleInput(PlayerController pc)
        {
            pc.HanldeOriginate(this);
            pc.HandleCardinalDirectionAim(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}
