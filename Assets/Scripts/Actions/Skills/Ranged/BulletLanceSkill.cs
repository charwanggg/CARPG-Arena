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
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect BeamVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Bullet Lance";
    void Awake()
    {
        
    }
    public SimpleAction GetSkillAction(IWeapon Weapon)
    {
        return new BulletLance(Weapon, SkillToken, this);
    }
    private class BulletLance : WeaponAction, AxialAiming, Originate
    {
        private BulletLanceSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => WeaponData.baActionCount;
        public override int STMCost => 20;
        public override bool IsAttack => true;
        public override int TargetRange => 20;
        public WeaponData WeaponData => Weapon.WeaponInfo;
        private float damage => Weapon.AD * 1.2f;
        public override Actor ActionUser { get; }
        private Vector2Int targetDirection;
        internal Vector2Int origin;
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
                if (_bits == null)
                {
                    CreateBits();
                }
                return _bits;
            }
        }
        public void CreateBits()
        {
            _bits = new List<IActionBit>();
            origin = ActionUser.ghost.BoardPosition;
            AOEHit aoeHit = new AOEHit()
            {
                ActionUser = this.ActionUser,
                Weapon = Weapon,
                Damage = damage,
            };
            _bits.Add(aoeHit);
            if (targetDirection == Vector2Int.zero) return;

            Vector2Int currSpace = origin + targetDirection;
            while (BattleField.Instance.WithinBounds(currSpace))
            {
                aoeHit.AddSpace(currSpace);
                currSpace += targetDirection;
            }

        }
        internal BulletLance(IWeapon wObj, GameObject t, BulletLanceSkill skObj)
        {
            ActionUser = wObj.Owner;
            Weapon = wObj;
            Owner = wObj.Owner;
            skillObj = skObj;
        }

        public void TargetDirection(Vector2Int dir)
        {
            targetDirection = dir;
            CreateBits();
        }

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                ActionUser.FaceDirection(targetDirection);

                yield return new WaitForSeconds(0.5f);
                skillObj.BeamVFX.Play();
                skillObj.BeamVFX.transform.position = ActionUser.GetProjectileSpawnPoint(
                    BattleField.Instance.BoardToWorldSpace(ActionUser.BoardPosition + targetDirection));
                
                float rot = (BattleField.HexRotations.TryGetValue(targetDirection, out var r) ? r : 0f) + 90f;
                skillObj.BeamVFX.transform.rotation = Quaternion.Euler(0f, rot, 0f);

                //yield return new WaitForSeconds(0.0f);

                AOEHit aoeHit = (AOEHit) Bits.ElementAt(0);
                Vector2Int currSpace = ActionUser.BoardPosition + targetDirection;

                float elapsed = 0f;
                while (BattleField.Instance.WithinBounds(currSpace))
                {
                    string info;
                    aoeHit.HitOn(currSpace, out info);
                    if (info != "no target")
                    {
                        aoeHit.DamageBonus += 0.4f;
                    }
                    if (info == "hit")
                    {
                        Weapon.TriggerHitVFX(BattleField.Instance.SpaceAt(currSpace).onThisSpace.GetModelCenter());
                    }
                    currSpace += targetDirection;
                    Debug.Log(currSpace + " " + info);
                    elapsed += 0.05f;
                    yield return new WaitForSeconds(0.05f);
                }

                yield return new WaitForSeconds(0.25f + (1f - elapsed));
            }
        }

        public void SetOrigin(Vector2Int og)
        {
            origin = og;
        }

        public override SimpleAction Copy()
        {
            BulletLance ret = new BulletLance(Weapon, Token, skillObj);
            ret.TargetDirection(targetDirection);
            return ret;
        }
        public override bool isInputComplete => targetDirection != Vector2Int.zero;
        public override IInputHandler GetInputHandler()
        {
            return new BulletLanceInput(this);
        }
    }

    private class BulletLanceInput : AxialDirectionInput
    {
        private BulletLance skillAction;
        public BulletLanceInput(BulletLance bulletLance) : base (bulletLance as AxialAiming)
        {
            skillAction = bulletLance;
        }

        public override void SetController(PlayerController c)
        {
            pc = c;
            AOEIndicator = (AOEBuilderIndicator) pc.im.GetIndicatorOfType(
                "AOE",
                IndicatorType.AOEBuilder);
            AOEIndicator.Reset();
            AOEIndicator.Show();
            skillAction.SetOrigin(pc.AssignedCharacter.ghost.BoardPosition);
            skillAction.TargetDirection(new Vector2Int(1, 0));

            BuildIndicator();
        }

        protected override void AimBasedOnInput(Vector2 pos)
        {
            Vector3 playerPos = pc.AssignedCharacter.ghost.transform.position;
            currDirection = pc.RayCastAxialDirection(pos, playerPos);
            skillAction.TargetDirection(currDirection);
            skillAction.SetOrigin(pc.AssignedCharacter.ghost.BoardPosition);
            AOEIndicator.Reset();
            BuildIndicator();
        }

        public void BuildIndicator()
        {
            AOEHit aoeHit = (AOEHit) skillAction.Bits[0];
            foreach (Vector2Int boardLoc in aoeHit.TargetSpaces)
            {
                AOEIndicator.AddSpace(boardLoc);
            }
            AOEIndicator.BuildIndicator();
        }
    }
}


