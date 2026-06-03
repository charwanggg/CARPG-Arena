using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class AlmightyShoveSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Almighty Shove";
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new AlmightyShove(weaponObj, this);
    }

    private class AlmightyShove : SimpleAction, SingleTarget, SpaceTarget
    {
        private AlmightyShoveSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 2;
        public override int STMCost => 20;
        public override int TargetRange => 1;
        private float damage => weaponObj.ATK * 0.6f;
        public override bool IsAttack => false;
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
        private List<IActionBit> _bits;
        public ITargetable Target { get; private set; }
        private Vector2Int targetLocation;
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
            MoveBit mb = new MoveBit(Target, targetLocation);
            _bits.Add(mb);

        }
        internal AlmightyShove(IWeapon wObj, AlmightyShoveSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
            inputState = 0;
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                yield return new WaitForSeconds(0.25f);
                float elapsed = 0f;
                float arcHeight = 1f;
                float time = 1f;
                Vector3 start = BattleField.Instance.BoardToWorldSpace(Target.BoardPosition);
                Debug.Log(start);
                Debug.Log(targetLocation);
                Vector3 end = BattleField.Instance.BoardToWorldSpace(targetLocation);

                if (BattleField.InStepRange(1, Actor.BoardPosition, Target.BoardPosition) && BattleField.InRange(2, Actor.BoardPosition, targetLocation))
                {
                    if (Target is IActor targetChar)
                    {
                        targetChar.TakeDamage((int)damage);
                    }
                    Bits.ElementAt(0).Resolve(out _);
                    while (elapsed < time)
                    {
                        float t = elapsed / time;
                        Vector3 linearPos = Vector3.Lerp(start, end, t);
                        float yOffset = arcHeight * 4f * (t - t * t);
                        Target.ObjectTransform.position = new Vector3(linearPos.x, linearPos.y + yOffset, linearPos.z);

                        elapsed += Time.deltaTime;
                        yield return null;
                    }
                    Target.ObjectTransform.position = end;
                }
                else
                {
                    Debug.Log("Out of Range");
                }
                yield return new WaitForSeconds(0.5f);
            }
        }
        private int inputState;
        public void TargetTargetable(ITargetable target)
        {
            if (target != null)
            {
                inputState = 1;
                Target = target;
                Debug.Log("Targetting" + Target);
            }
        }

        public void TargetSpace(Vector2Int boardSpace)
        {
            if (BattleField.InRange(2, Actor.ghost.BoardPosition, boardSpace))
            {
                targetLocation = boardSpace;
                inputState = 2;
                CreateBits();
            }
            else
            {
                Debug.Log("out of range");
            }
            
        }
        
        public override SimpleAction Copy()
        {
            AlmightyShove ret = new AlmightyShove(weaponObj, skillObj);
            ret.TargetTargetable(Target);
            ret.TargetSpace(targetLocation);
            return ret;
        }
        public override bool isInputComplete => (inputState == 2);

        public override IInputHandler GetInputHandler()
        {
            return new SingleTargetInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }
}

