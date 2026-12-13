using System.Collections;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.VFX;

public class TheMissileSkill : MonoBehaviour, ISkillObj
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] public AnimationClip animClip;
    [SerializeField] private SkillData skillData;
    public SkillData Data => skillData;
    [SerializeField] public GameObject TheMissilePrefab;
    [SerializeField] public GameObject Explosion;
    public string SkillName => skillData.DisplayName;
    void Awake()
    {
        
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new TheMissileAction(Weapon, this);
    }

    private class TheMissileAction : SkillAction, SpaceTarget, Originate, IDamaging
    {
        public override IChoiceCodec ChoiceCodec => SpaceTargetCodec.Instance;
        private TheMissileSkill skillObj;
        public override string ActionName => skillObj.SkillName;
        public override GameObject Token => GeneralInfoManager.Instance.MakeSkillToken(skillObj.skillData.Icon);
        public override ResourceCost BaseCost => new ResourceCost(ac: 5, stm: 20, ammo: 1);
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Range;
         public float Damage(int ind = 0) => ind == 0 ? Weapon.ATK * 0.9f : 0f;
        public Vector2Int Size => new Vector2Int(3, 3);
        public override Actor ActionUser { get; }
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
        private void CreateBits()
        {
            //Center Damage
            _bits = new List<IActionBit>();
            AOEHit centerHit = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
            centerHit.AddSpace(TargetedSpace); // Center 1x1 area
            _bits.Add(centerHit);

            //Rad 1 AOE damage
            AOEHit surroundingHit = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
            _bits.Add(surroundingHit);

            List<Vector2Int> aoe = BattleField.Instance.GetAreaOfEffect(1);

            foreach (Vector2Int pos in aoe)
            {
                Vector2Int target = pos + TargetedSpace;
                if (!BattleField.Instance.WithinBounds(target)) continue;
                surroundingHit.AddSpace(target);
            }

            //Rad 2 AOE damage
            AOEHit surroundingHit2 = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = Damage(),
            };
            _bits.Add(surroundingHit2);

            aoe = BattleField.Instance.GetAreaOfEffect(2);

            foreach (Vector2Int pos in aoe)
            {
                Vector2Int target = pos + TargetedSpace;
                if (!BattleField.Instance.WithinBounds(target)) continue;
                surroundingHit2.AddSpace(target);
            }
        }

        internal TheMissileAction(IWeapon wObj, TheMissileSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
            SourceSkill = skObj;
        }
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.FacePosition(TargetedSpace);
                
                yield return new WaitForSeconds(0.5f);

                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                yield return new WaitForSeconds(0.15f);

                GameObject arrowObj = Instantiate(skillObj.TheMissilePrefab);
                Transform arrow = arrowObj.transform;
                Vector3 start = ActionUser.GetModelCenter() + Vector3.up;
                Vector3 end = BattleField.Instance.BoardToWorldSpace(TargetedSpace);
                const float arcHeight = 8f;
                const float totalTime = 1f;
                arrow.position = start;

                float gravity = -8f * arcHeight / (totalTime * totalTime);
                float initialVelocityY = (end.y - start.y) / totalTime
                    - 0.5f * gravity * totalTime;
                Vector3 horizontalDisplacement = new Vector3(end.x - start.x, 0f, end.z - start.z);
                Vector3 horizontalVelocity = horizontalDisplacement / totalTime;
                Vector3 velocity = new Vector3(
                    horizontalVelocity.x,
                    initialVelocityY,
                    horizontalVelocity.z);
                float elapsed = 0f;

                while (elapsed < totalTime)
                {
                    float deltaTime = Time.deltaTime;
                    elapsed += deltaTime;
                    velocity.y += gravity * deltaTime;
                    arrow.position += velocity * deltaTime;

                    if (velocity.sqrMagnitude > 0.0001f)
                    {
                        arrow.transform.up = velocity;
                    }

                    yield return null;
                }

                arrow.position = end;
                Destroy(arrow.gameObject);

                GameObject explosion = Instantiate(skillObj.Explosion);
                explosion.transform.position = end;

                string info;
                Bits[0].Resolve(out info);
                Bits[1].Resolve(out info);
                yield return new WaitForSeconds(0.4f);
                Bits[2].Resolve(out info);

                yield return new WaitForSeconds(0.6f);
            }
        }

        public override SimpleAction Copy()
        {
            TheMissileAction ret = new TheMissileAction(Weapon, skillObj);
            return ret;
        }

        public Vector2Int TargetedSpace { get; private set; }
        private bool hasTargetSpace;
        private Vector2Int? originOverride;
        public bool CanTargetSpace(Vector2Int coords, ActionPlanningContext context)
        {
            Actor actor = context.Actor ?? ActionUser;
            return BattleField.Instance.WithinBounds(coords)
                && BattleField.InRange(TargetRange, originOverride ?? context.GetPosition(actor), coords);
        }

        public void TargetSpace(Vector2Int coords)
        {
            if (!CanTargetSpace(coords, new ActionPlanningContext(ActionUser))) return;

            TargetedSpace = coords;
            hasTargetSpace = true;
            CreateBits();
        }

        public void SetOrigin(Vector2Int origin) => originOverride = origin;

        public override bool isInputComplete => hasTargetSpace;
        public override IInputHandler GetInputHandler()
        {
            return new TheMissileInput(this);
        }
    } 

    public class TheMissileInput : SpaceTargetInput
    {
        private const string InnerAreaIndicatorId = "AOE";
        private const string OuterAreaIndicatorId = "AOE 2";
        public TheMissileInput (SpaceTarget missile) : base(missile)
        {
            
        }

        public override void SetController(PlayerController c)
        {
            
            base.SetController(c);
            Vector3 origin = c.AssignedCharacter.ghost.transform.position;
            c.Indicators.ShowAreaRadius(InnerAreaIndicatorId, 1, origin);
            c.Indicators.ShowAreaRadius(OuterAreaIndicatorId, 2, origin);
        }

        public override void OnMouseMove(Vector2 pos)
        {
            Space s = pc.RaycastSpace(pos);
            if (s == null) return;
            hoveredSpace = s;
            Vector3 position = s.gameObject.transform.position;
            pc.Indicators.ShowPoint(SpaceIndicatorId, position);
            pc.Indicators.ShowAreaRadius(InnerAreaIndicatorId, 1, position);
            pc.Indicators.ShowAreaRadius(OuterAreaIndicatorId, 2, position);
        }

        public override void HideIndicators()
        {
            base.HideIndicators();
            pc?.Indicators.Hide(InnerAreaIndicatorId);
            pc?.Indicators.Hide(OuterAreaIndicatorId);
        }

    }
}


