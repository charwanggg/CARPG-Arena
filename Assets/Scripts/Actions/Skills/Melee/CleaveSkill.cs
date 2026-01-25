using System.Collections;
using System.Collections.Generic;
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
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new Cleave(weaponObj, SkillToken, this);
    }
    private class Cleave : IAction, CardinalAiming, Originate
    {
        private CleaveSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost => 20;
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
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => WeaponData.baActionCount;
        private float damage => weaponObj.AD * 1.15f;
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
            if (targetDirection.y != 0)
            {
                //Debug.Log("Targeting Forward or Back");
                for (int i = -1; i <= 1; i++)
                {
                    int x = origin.x + i;
                    for (int j = 0; j <= WeaponData.range.y; j++)
                    {
                        int y = origin.y + j * (int)Mathf.Sign(targetDirection.y);
                        // Debug.Log(new Vector2Int(x, y));
                        if (BattleField.Instance.withinBounds(new Vector2Int(x, y)))
                        {

                            IBoardEntity unit = BattleField.Instance.Board[x, y].onThisSpace;
                            if (unit != null && unit is ITargetable && unit != Actor)
                            {

                                HitBit hb = new HitBit()
                                {
                                    Actor = Actor,
                                    Damage = damage,
                                    Range = WeaponData.range,
                                    Target = (ITargetable)unit
                                };
                                _bits.Add(hb);
                            }
                        }
                    }
                }
            }
            else
            {
                int reach = WeaponData.range.y;
                for (int i = -reach; i <= reach; i++)
                {
                    int x = origin.x;
                    int y = origin.y + i;
                    if (BattleField.Instance.WithinBounds(new Vector2Int(x, y)))
                    {
                        IBoardEntity unit = BattleField.Instance.Board[x, y].onThisSpace;
                        if (unit != null && unit is ITargetable)
                        {
                            HitBit hb = new HitBit()
                            {
                                Actor = Actor,
                                Damage = damage,
                                Range = WeaponData.range,
                                Target = (ITargetable)unit,
                            };
                        }
                    }
                    x = Actor.BoardPosition.x + 1 * (int)Mathf.Sign(targetDirection.y);
                    if (BattleField.Instance.WithinBounds(new Vector2Int(x, y)))
                    {
                        IBoardEntity unit = BattleField.Instance.Board[x, y].onThisSpace;
                        if (unit != null && unit is ITargetable)
                        {
                            HitBit hb = new HitBit()
                            {
                                Actor = Actor,
                                Damage = damage,
                                Range = WeaponData.range,
                                Target = (ITargetable)unit,
                            };
                            _bits.Add(hb);
                        }
                    }
                }
            }
        }
        internal Cleave(IWeapon wObj, GameObject t, CleaveSkill skObj)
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
                skillObj.SlashVFX.enabled = true;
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
                foreach (IActionBit bit in Bits)
                {
                    string info;
                    bit.Resolve(out info);
                    if (info == "hit")
                    {
                        skillObj.HitVFX.enabled = true;
                        skillObj.HitVFX.Play();
                        skillObj.HitVFX.transform.position = ((HitBit)bit).Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    }
                }
                yield return new WaitForSeconds(1f);
                skillObj.SlashVFX.Stop();
                skillObj.HitVFX.Stop();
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
            Cleave ret = new Cleave(weaponObj, Token, skillObj);
            ret.TargetDirection(targetDirection);
            return ret;
        }
        public bool isInputComplete => (targetDirection != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HanldeOriginate(this);
            pc.HandleCardinalDirectionAim(this);
        }
    }
}
