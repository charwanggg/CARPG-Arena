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
    [SerializeField] public AnimationData animData;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Cleave";
    void Awake()
    {
    }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new Cleave(weaponObj, this);
    }
    private class Cleave : SimpleAction, AxialAiming, RectangleAOE
    {
        private CleaveSkill skillObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => weaponObj.WeaponInfo.baActionCount;
        public override int STMCost => 20;
        private float damage => weaponObj.AD * 1.15f;
        public override int TargetRange => weaponObj.Range;
        public override bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(weaponObj.Range * 2 + 1, weaponObj.Range + 1);
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("You cleave and hit all enemies in your Attack Range in front of you.");
                return desc.ToString();
            }
        }
        private IWeapon weaponObj;
        public override IActor Actor { get; }
        private Vector2Int targetDirection;
        internal Vector2Int origin;
        private List<IActionBit> _bits;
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
        internal void CreateBits()
        {
            _bits = new List<IActionBit>();
            origin = Actor.ghost.BoardPosition;
            AOEHit cleaveHit = new AOEHit()
            {
                Actor = this.Actor,
                Damage = damage,
            };
            _bits.Add(cleaveHit);

            List<Vector2Int> potential = BattleField.Instance.GetAreaOfEffect(weaponObj.Range);
            Vector3 targetDirectionWorld =
                BattleField.Instance.BoardToWorldDirection(targetDirection).normalized;

            foreach (Vector2Int boardLoc in potential)
            {
                Vector3 targetDirWorld = BattleField.Instance.BoardToWorldDirection(boardLoc);
                if (Vector3.Dot(targetDirWorld, targetDirectionWorld) > 0)
                {
                    Debug.Log(boardLoc +" " + targetDirectionWorld + " " + targetDirWorld + " " + Vector3.Dot(targetDirWorld, targetDirectionWorld));
                    cleaveHit.AddSpace(boardLoc + origin);
                }
            }
        }
        internal Cleave(IWeapon wObj, CleaveSkill skObj)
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
                ((Hero)Actor).FaceDirection(targetDirection);
                yield return new WaitForSeconds(0.83f);
                skillObj.SlashVFX.Play();
                skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                skillObj.SlashVFX.transform.localScale = new Vector3(TargetRange, TargetRange, TargetRange);
                float rot = (BattleField.HexRotations.TryGetValue(targetDirection, out var r) ? r : 0f) + 90f;
                
                if (weaponObj.InHand == 0)
                {
                    skillObj.SlashVFX.transform.rotation = Quaternion.Euler(0f, rot, 180f);
                }
                else
                {
                    skillObj.SlashVFX.transform.rotation = Quaternion.Euler(0f, rot, 0f);
                }
                

                yield return new WaitForSeconds(0.15f);

                string info;
                AOEHit hb = (AOEHit) Bits.ElementAt(0);
                foreach (Vector2Int s in hb.TargetSpaces)
                {
                    hb.HitOn(s, out info);
                    if (info == "hit")
                    {
                        weaponObj.TriggerHitVFX(BattleField.Instance.BoardToWorldSpace(s) + new Vector3(0, 1.4f, 0));
                    }
                }
                yield return new WaitForSeconds(0.5f);
            }
        }

        public void TargetDirection(Vector2Int dir)
        {
            targetDirection = dir;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            Cleave ret = new Cleave(weaponObj, skillObj);
            ret.TargetDirection(targetDirection);
            return ret;
        }
        public override bool isInputComplete => (targetDirection != null);
        public override IInputHandler GetInputHandler()
        {
            return new CleaveInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            //pc.DefaultInitializeInput(this);
        }
    }

    private class CleaveInput : AxialDirectionInput
    {
        private Cleave skillAction;
        public CleaveInput(Cleave cleave) : base (cleave as AxialAiming)
        {
            skillAction = cleave;
        }


        public override void SetController(PlayerController c)
        {
            pc = c;
            AOEIndicator = (AOEBuilderIndicator) pc.im.GetIndicatorOfType("AOE", IndicatorType.AOEBuilder);
            skillAction.TargetDirection(new Vector2Int(1, 0));
            skillAction.CreateBits();

            AOEIndicator.Reset();
            AOEIndicator.ResetRotation();
            AOEIndicator.Show();
            

            AOEHit aoe = (AOEHit) skillAction.Bits[0];
            foreach (Vector2Int boardLoc in aoe.TargetSpaces)
            {
                AOEIndicator.AddSpace(boardLoc - skillAction.origin);
            }
            AOEIndicator.BuildIndicator();
            AOEIndicator.MoveIndicator(BattleField.Instance.BoardToWorldSpace(skillAction.Actor.ghost.BoardPosition));
            AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
            Debug.Log("OVERRIDE CALLED");
        }

    }
}

