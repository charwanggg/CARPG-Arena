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
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new BulletLance(weaponObj, SkillToken, this);
    }
    private class BulletLance : IAction, FrontBackAim, Originate, RectangleAOE
    {
        private BulletLanceSkill skillObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public int ActionCost => WeaponData.baActionCount;
        public int STMCost => 20;
        public int TargetRange => 20;
        private float damage => weaponObj.AD * 1.15f;
        public bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(20, 1);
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
        public ICharacter Actor { get; private set; }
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
            int x = origin.x;
            int y = origin.y + direction;
            AOEHit aoeHit = new AOEHit()
            {
                Actor = this.Actor,
                Damage = damage,
            };
            Debug.Log(Actor.BoardPosition);
            _bits.Add(aoeHit);
            while (BattleField.Instance.withinBounds(new Vector2Int(x, y)))
            {
                aoeHit.AddSpace(new Vector2Int(x, y));
                Debug.Log(new Vector2Int(x, y) + " " + BattleField.Instance.Board[x, y].onThisSpace);
                y += direction;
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
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                yield return new WaitForSeconds(0.83f);
                skillObj.BeamVFX.Play();
                skillObj.BeamVFX.transform.position = BattleField.BoardToWorldSpace(Actor.BoardPosition) + new Vector3(1.5f, 1.5f, 0f);
                skillObj.BeamVFX.transform.rotation = direction > 0 ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.Euler(0f, 270f, 0f);

                yield return new WaitForSeconds(0.15f);

                AOEHit aoeHit = (AOEHit) Bits.ElementAt(0);
                Vector2Int curr = Actor.BoardPosition + new Vector2Int(0, direction);
                while (BattleField.Instance.withinBounds(curr))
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

        public IAction Copy()
        {
            BulletLance ret = new BulletLance(weaponObj, Token, skillObj);
            ret.TargetFrontBack(direction);
            return ret;
        }
        public bool isInputComplete => true;
        public IInputHandler GetInputHandler()
        {
            return null;
        }
        public void HandleInput(PlayerController pc)
        {
            pc.HanldeOriginate(this);
            pc.HandleFrontBackAim(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}