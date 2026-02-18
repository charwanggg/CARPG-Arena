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
    [SerializeField] public VisualEffect HitVFX;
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
        public int ActionCost => weaponData.baActionCount;
        public int STMCost => 20;
        private float damage => weaponObj.AD * 1.15f;
        public int TargetRange => weaponData.Range;
        public bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(weaponData.Range * 2 + 1, weaponData.Range + 1);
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
        private WeaponData weaponData => weaponObj.WeaponInfo;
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

            
            int range = weaponData.Range;

            for (int dx = -range; dx <= range; dx++)
            {
                for (int dy = -range; dy <= range; dy++)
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
                Actor.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(0.83f);
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);

                float rot = 0f;
                if (targetDirection == new Vector2Int(0, 1))
                    rot = 90f;
                else if (targetDirection == new Vector2Int(1, 0))
                    rot = 0f;
                else if (targetDirection == new Vector2Int(0, -1))
                    rot = 270f;
                else if (targetDirection == new Vector2Int(-1, 0))
                    rot = 180f;
                skillObj.SlashVFX.transform.rotation = Quaternion.Euler(0f, rot, 0f);

                yield return new WaitForSeconds(0.15f);

                string info;
                Bits.ElementAt(0).Resolve(out info);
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
