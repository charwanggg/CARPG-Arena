using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class JacksSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public VisualEffect VFX;
    [SerializeField] public GameObject SkillToken;
    [SerializeField] public GameObject FieldConditionPrefab;
    public string SkillName => "Jacks";
    void Awake()
    {
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new Jacks(Weapon, this);
    }

    private class Jacks : SkillAction, MovementAim, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => MoveActionCodec.Instance;
        private JacksSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 15);
        public override bool IsAttack => false;
        public override int TargetRange => ((Hero)ActionUser).MoveSpeed;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        public override Actor ActionUser { get; }
        public Vector2Int Destination => mhelper.Destination;
        private List<IActionBit> _bits;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        public override List<IActionBit> Bits
        {
            get
            {
                List<IActionBit> ret = new List<IActionBit>();
                foreach (MoveBit m in mhelper.Moves)
                {
                    ret.Add((IActionBit)m);
                }
                return ret;
            }
        }
        public float Damage(int ind = 0) => ind == 0 ? 5f : 0f;
        public int spacesLeft => mhelper.SpacesLeft;
        public List<Vector2Int> path
        {
            get
            {
                List<Vector2Int> ret = new List<Vector2Int>();
                ret.Add(mhelper.Starting);
                foreach (MoveBit m in mhelper.Moves)
                {
                    ret.Add(m.destination);
                }
                return ret;
            }
        }
        private MovementHelper mhelper;

        public Vector2Int PathTo(Vector2Int v)
        {
            return mhelper.DefaultPathTo(v);
        }
        public Vector2Int Clear()
        {
            mhelper.Reset();
            return mhelper.Starting;
        }
        private float AmimationMoveSpeed;
        internal Jacks(IWeapon wObj, JacksSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
            mhelper = new MovementHelper(ActionUser, ((Hero)ActionUser).MoveSpeed);
            AmimationMoveSpeed = (((Hero)ActionUser).MoveSpeed) * 5f / 3f;
        }
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                yield return new WaitForSeconds(0.25f);
                ActionUser.CharAnimator.Animator.SetBool("isSprinting", true);
                yield return new WaitForSeconds(0.15f);
                
                foreach (IActionBit bit in Bits)
                {
                    Vector2Int putJacksHere = ActionUser.BoardPosition;
                    string info;
                    MoveBit mBit = (MoveBit)bit;
                    bit.Resolve(out info);
                    if (info == "fail")
                    {
                        break;
                    }

                    float ResolveDuration = 0.2f;
                    if (AmimationMoveSpeed != 0)
                    {
                        ResolveDuration = 1 / AmimationMoveSpeed;
                    }
                    Vector3 start = ActionUser.ObjectTransform.position;
                    Vector3 end = BattleField.Instance.BoardToWorldSpace(mBit.destination);
                    float elapsed = 0f;
                    while (elapsed < ResolveDuration)
                    {
                        float t = elapsed / ResolveDuration;
                        ActionUser.ObjectTransform.position = Vector3.Lerp(start, end, t);
                        elapsed += Time.deltaTime;
                        yield return null;
                    }
                    ActionUser.ObjectTransform.position = end;

                    BattleField.Instance.SpaceAt(putJacksHere).ApplyFieldCondition(
                        new JacksField(skillObj, Damage(), 2)
                    );
                }
                ActionUser.CharAnimator.Animator.SetBool("isSprinting", false);
                yield return new WaitForSeconds(0.3f);
            }
        }


        public override SimpleAction Copy()
        {
            Jacks ret = new Jacks(Weapon, skillObj);
            return ret;
        }

        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new MovementInput(this);
        }
}

    internal class JacksField : IFieldCondition
    {
        private float damage;
        private GameObject _fieldConditionObject;
        public GameObject FieldConditionObject => _fieldConditionObject;
        private JacksSkill skillObj;
        private Space space;
        private int roundsRemaining;
        internal JacksField (JacksSkill js, float dmg, int dur)
        {
            damage = dmg;
            skillObj = js;
            roundsRemaining = dur;
            DuelManager.Instance.OnRoundEnd += DurationTickDown; 
        }

        private void DurationTickDown()
        {
            roundsRemaining--;
            Debug.Log("ROUNDS REMAINING" + roundsRemaining);
            if (roundsRemaining == 0)
            {
                if (space.fieldCondition == this)
                {
                    space.RemoveFieldCondition();
                }
            }
        }

        public void HandleApply(Space on)
        {
            space = on;
            _fieldConditionObject = Instantiate(skillObj.FieldConditionPrefab, 
                BattleField.Instance.BoardToWorldSpace(on.boardPosition), Quaternion.identity);
            _fieldConditionObject.transform.localScale = new Vector3(BattleField.Instance.meter, 1f, BattleField.Instance.meter);
        }
        public void HandleEnter(IBoardEntity unit, Space from)
        {
            if (unit is Actor)
            {
                ((Actor) unit).TakeFinalDamage(damage);
            }   
        }
        public void HandleExit(IBoardEntity unit, Space to)
        {
            
        }
        public void HandleRemove()
        {
            Destroy(_fieldConditionObject);
        }
    }
}


