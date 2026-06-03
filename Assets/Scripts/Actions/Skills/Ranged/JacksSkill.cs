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
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new Jacks(weaponObj, this);
    }

    private class Jacks : SimpleAction, Movement, MovementAim
    {
        private JacksSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int TargetRange => ((Hero)Actor).MoveSpeed;
        public override int ActionCost => 1;
        public override int STMCost => 15;
        public override bool IsAttack => true;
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
        private float damage => 5; 
        public override IActor Actor { get; }
        public int spacesLeft => mhelper.SpacesLeft;
        public Vector2Int Destination => mhelper.Destination;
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
        private List<IActionBit> _bits;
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
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
            mhelper = new MovementHelper(Actor, ((Hero)Actor).MoveSpeed);
            AmimationMoveSpeed = (((Hero)Actor).MoveSpeed) * 5f / 3f;
        }
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                yield return new WaitForSeconds(0.25f);
                Actor.CharAnimator.Animator.SetBool("isSprinting", true);
                yield return new WaitForSeconds(0.15f);
                
                foreach (IActionBit bit in Bits)
                {
                    Vector2Int putJacksHere = Actor.BoardPosition;
                    string info;
                    MoveBit mBit = (MoveBit)bit;
                    bit.Resolve(out info);
                    float ResolveDuration = 0.2f;
                    if (AmimationMoveSpeed != 0)
                    {
                        ResolveDuration = 1 / AmimationMoveSpeed;
                    }
                    Vector3 start = Actor.ObjectTransform.position;
                    Vector3 end = BattleField.Instance.BoardToWorldSpace(mBit.destination);
                    float elapsed = 0f;
                    while (elapsed < ResolveDuration)
                    {
                        float t = elapsed / ResolveDuration;
                        Actor.ObjectTransform.position = Vector3.Lerp(start, end, t);
                        elapsed += Time.deltaTime;
                        yield return null;
                    }
                    Actor.ObjectTransform.position = end;

                    BattleField.Instance.SpaceAt(putJacksHere).ApplyFieldCondition(
                        new JacksField(skillObj, 5, 2)
                    );
                }
                Actor.CharAnimator.Animator.SetBool("isSprinting", false);
                yield return new WaitForSeconds(0.3f);
            }
        }


        public override SimpleAction Copy()
        {
            Jacks ret = new Jacks(weaponObj, skillObj);
            return ret;
        }

        public override bool isInputComplete => true;
        public override IInputHandler GetInputHandler()
        {
            return new MovementInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }
    }

    internal class JacksField : IFieldCondition
    {
        private int damage;
        private GameObject _fieldConditionObject;
        public GameObject FieldConditionObject => _fieldConditionObject;
        private JacksSkill skillObj;
        private Space space;
        private int roundsRemaining;
        internal JacksField (JacksSkill js, int dmg, int dur)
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
                BattleField.Instance.BoardToWorldSpace(on.boardPosition) + Vector3.up * 0.1f, Quaternion.identity);
        }
        public void HandleEnter(IBoardEntity unit, Space from)
        {
            if (unit is IActor)
            {
                ((IActor) unit).TakeDamage(damage);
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

