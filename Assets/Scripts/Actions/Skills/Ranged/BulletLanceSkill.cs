using System.Collections;
using System.Collections.Generic;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class BulletLanceSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Bullet Lance";
    void Awake()
    {
        HitVFX.enabled = false;
        SlashVFX.enabled = false;
    }
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new BulletLance(weaponObj, SkillToken, this);
    }
    private class BulletLance : IAction, FrontBackAim, Originate
    {
        private BulletLanceSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int STMCost
        {
            get
            {
                int extra = 0;
                if (ActionCost == 1) extra = 5;
                else if (ActionCost == 2) extra = 10;
                else if (ActionCost == 3) extra = 20;
                return 15 + extra;
            }
        }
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

        private int direction;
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
            int playerDirection = direction;
            float currentDamage = damage;
            int laneY = origin.y;

            int x = origin.x + direction;
            int y = laneY;
            float currDamage = damage;
            while (BattleField.Instance.withinBounds(new Vector2Int(x, y)))
            {
                IBoardEntity unit = BattleField.Instance.Board[x, y].onThisSpace;
                if (unit != null && unit is ICharacter && unit != Actor)
                {
                    HitBit hb = new HitBit()
                    {
                        Actor = Actor,
                        Damage = currDamage,
                        Range = WeaponData.range,
                        Target = (ICharacter)unit
                    };
                    _bits.Add(hb);
                    currDamage *= 1.25f;
                }
                x += direction;
            }

        }
        internal BulletLance(IWeapon wObj, GameObject t, BulletLanceSkill skObj)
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
            BulletLance ret = new BulletLance(weaponObj, Token, skillObj);
            ret.TargetDirection(targetDirection);
            return ret;
        }
        public bool isInputComplete => (targetDirection != null);
        public void HandleInput(PlayerController pc)
        {
            pc.HandleFrontBackAim(this);
        }

        public void TargetFrontBack(int dir)
        {
            direction = dir;
            CreateBits();
        }
    }
}