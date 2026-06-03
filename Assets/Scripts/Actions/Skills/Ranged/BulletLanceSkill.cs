using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class BulletLanceSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect BeamVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Bullet Lance";
    void Awake()
    {
        
    }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new BulletLance(weaponObj, SkillToken, this);
    }
    private class BulletLance : SimpleAction, FrontBackAim, Originate, RectangleAOE
    {
        private BulletLanceSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => WeaponData.baActionCount;
        public override int STMCost => 20;
        public override int TargetRange => 20;
        private float damage => weaponObj.AD * 1.15f;
        public override bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(20, 1);
        public override string Description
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
        public override IActor Actor { get; }
        private Vector2Int origin;
        private List<IActionBit> _bits;

        private int direction;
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
            int x = origin.x;
            int y = origin.y + direction;
            AOEHit aoeHit = new AOEHit()
            {
                Actor = this.Actor,
                Damage = damage,
            };
            Debug.Log(Actor.BoardPosition);
            _bits.Add(aoeHit);
            while (BattleField.Instance.WithinBounds(new Vector2Int(x, y)))
            {
                aoeHit.AddSpace(new Vector2Int(x, y));
                Debug.Log(new Vector2Int(x, y) + " " + BattleField.Instance.SpaceAt(x, y).onThisSpace);
                y += direction;
            }

        }
        internal BulletLance(IWeapon wObj, GameObject t, BulletLanceSkill skObj)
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
                yield return new WaitForSeconds(0.83f);
                skillObj.BeamVFX.Play();
                skillObj.BeamVFX.transform.position = BattleField.Instance.BoardToWorldSpace(Actor.BoardPosition) + new Vector3(1.5f, 1.5f, 0f);
                skillObj.BeamVFX.transform.rotation = direction > 0 ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(0f, 270f, 0f);

                yield return new WaitForSeconds(0.15f);

                AOEHit aoeHit = (AOEHit) Bits.ElementAt(0);
                Vector2Int curr = Actor.BoardPosition + new Vector2Int(0, direction);
                while (BattleField.Instance.WithinBounds(curr))
                {
                    string info;
                    aoeHit.HitOn(curr, out info);
                    if (info != "no target")
                    {
                        aoeHit.DamageBonus += 0.25f;
                    }
                    curr.y += direction;
                    Debug.Log(curr + " " + info);
                }
            }
        }
        public void TargetFrontBack(int dir)
        {
            direction = dir;
            CreateBits();
        }

        public void SetOrigin(Vector2Int og)
        {
            origin = og;
        }

        public override SimpleAction Copy()
        {
            BulletLance ret = new BulletLance(weaponObj, Token, skillObj);
            ret.TargetFrontBack(direction);
            return ret;
        }
        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return null;
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}

