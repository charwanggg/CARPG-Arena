using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;

public class LeapStrikeSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public GameObject slashBullet;
    [SerializeField] public Transform dashTrail;
    [SerializeField] public GameObject SkillToken;

    public string SkillName => "Leap Strike";

    public SimpleAction GetSkillAction(IWeapon weapon)
    {
        return new LeapStrike(weapon, this);
    }

    public class LeapStrike : WeaponAction, Movement, SpaceTarget, AxialAiming
    {
        private LeapStrikeSkill skillObj;

        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public override int ActionCost => 3;
        public override int STMCost => 25;
        public override bool IsAttack => true;
        public override int TargetRange => Weapon.Owner.STR / 5;
        public override Actor ActionUser { get; }

        //Movement
        public int spacesLeft {get; private set; }
        public Vector2Int Starting {get; private set; }
        public Vector2Int Destination {get; private set; }
        public List<Vector2Int> path
        {
            get
            {
                List<Vector2Int> ret = new List<Vector2Int>
                {
                    Starting,
                    Destination
                };
                return ret;
            }
        }

        private List<IActionBit> _bits;

        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("Describe what the skill does.");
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

        public LeapStrike(IWeapon weapon, LeapStrikeSkill skill)
        {
            ActionUser = weapon.Owner;
            Weapon = weapon;
            Owner = weapon.Owner;
            spacesLeft = TargetRange;
            skillObj = skill;
        }

        public void CreateBits()
        {
            _bits = new List<IActionBit>();
            _bits.Add(new MoveBit(ActionUser, Starting, Destination));
            AOEHit aoeDamage = new AOEHit()
            {
                ActionUser = ActionUser,
                Damage = 0.75f * Weapon.ATK,
                Weapon = Weapon
            };

            AOEHit aoeDamage2 = new AOEHit()
            {
                ActionUser = ActionUser,
                Damage = 0.75f * Weapon.ATK,
                Weapon = Weapon
            };

            aoeDamage.AddSpace(Destination + targetDirection);
            aoeDamage2.AddSpace(Destination + targetDirection);
            aoeDamage2.AddSpace(Destination + targetDirection * 2);
            aoeDamage2.AddSpace(Destination + targetDirection * 3);

            _bits.Add(aoeDamage);
            _bits.Add(aoeDamage2);
        }

        

        public override IEnumerator ResolveCoroutine
        {
            get
            {
                ActionUser.ConsumeSTM(STMCost);
                
                
                yield return new WaitForSeconds(0.25f);
                ActionUser.FaceDirection(targetDirection);
                ActionUser.CharAnimator.PlayAnim(skillObj.animClip);
                float elapsed = 0f;
                float arcHeight = 4f;
                float time = 1f;
                Vector3 start = BattleField.Instance.BoardToWorldSpace(ActionUser.BoardPosition);
                Vector3 end = BattleField.Instance.BoardToWorldSpace(Destination);


                skillObj.dashTrail.transform.position = ActionUser.GetModelCenter();
                skillObj.dashTrail.transform.rotation = ActionUser.CharAnimator.Animator.transform.rotation;
                skillObj.dashTrail.SetParent(ActionUser.CharAnimator.Animator.transform);
                skillObj.dashTrail.gameObject.SetActive(true);
                Bits.ElementAt(0).Resolve(out string moveInfo);
                if (moveInfo == "fail")
                {
                    skillObj.dashTrail.gameObject.SetActive(false);
                    yield break;
                }

                while (elapsed < time)
                {
                    float t = elapsed / time;
                    Vector3 linearPos = Vector3.Lerp(start, end, t);
                    float yOffset = arcHeight * 4f * (t - t * t);
                    ActionUser.ObjectTransform.position = new Vector3(linearPos.x, linearPos.y + yOffset, linearPos.z);

                    elapsed += Time.deltaTime;
                    yield return null;
                }
                ActionUser.ObjectTransform.position = end;
                string info;
                Bits[1].Resolve(out info);

                AOEHit slashHit = (AOEHit) Bits[2];
                GameObject bullet = Instantiate(skillObj.slashBullet);
                bullet.transform.position = end;

                Vector3 slashDirection = BattleField.Instance.BoardToWorldSpace(Destination + targetDirection) - end;
                slashDirection.y = 0f;
                bullet.transform.forward = slashDirection.normalized;

                const float bulletSpeed = 20f;
                foreach (Vector2Int targetSpace in slashHit.TargetSpaces)
                {
                    Vector3 targetPosition = BattleField.Instance.BoardToWorldSpace(targetSpace);
                    while ((bullet.transform.position - targetPosition).sqrMagnitude > 0.0001f)
                    {
                        bullet.transform.position = Vector3.MoveTowards(
                            bullet.transform.position,
                            targetPosition,
                            bulletSpeed * Time.deltaTime);
                        yield return null;
                    }

                    bullet.transform.position = targetPosition;
                    slashHit.HitOn(targetSpace, out info);
                    if (info == "hit")
                    {
                        Weapon.TriggerHitVFX(BattleField.Instance.SpaceAt(targetSpace).onThisSpace.GetModelCenter());
                    }
                }

                skillObj.dashTrail.gameObject.SetActive(false);
                yield return new WaitForSeconds(0.5f);
            }
        }

        public void TargetSpace(Vector2Int boardSpace)
        {
            Starting = ActionUser.ghost.BoardPosition;
            if (BattleField.InRange(spacesLeft, ActionUser.ghost.BoardPosition, boardSpace))
            {
                if (BattleField.Instance.WithinBounds(boardSpace))
                {
                    Destination = boardSpace;
                }
            }
            else
            {
                Debug.Log("out of range");
            }
        }
        private Vector2Int targetDirection;
        public void TargetDirection(Vector2Int dir)
        {
            targetDirection = dir;
            CreateBits();
        }

        public override SimpleAction Copy()
        {
            LeapStrike copy = new LeapStrike(Weapon, skillObj);
            return copy;
        }

        public override bool isInputComplete => Destination != null;
        public override IInputHandler GetInputHandler()
        {
            return new LeapStrikeInput(this);
        }
    }

    public class LeapStrikeInput : IInputHandler, IUndoableInput
    {
        protected LeapStrike leapStrike;
        protected PlayerController pc;
        protected DotIndicator spaceIndicator;
        protected GhostIndicator ghostIndicator;
        protected AOEBuilderIndicator AOEIndicator;
        protected int range;
        protected int currentStage;
        public LeapStrikeInput(LeapStrike ls)
        {
            leapStrike = ls;
            range = leapStrike.TargetRange;
        }

        public virtual void FirstInitialize()
        {
            pc.PlayerCanvas.inputInfo.Open();
            pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Leap");
        }

        public virtual void SetController(PlayerController c)
        {
            pc = c;
            spaceIndicator = (DotIndicator) pc.im.GetIndicatorOfType("Dot", IndicatorType.Dot);
            spaceIndicator.Show();

            ghostIndicator = (GhostIndicator) pc.im.GetIndicatorOfType("ghost1", IndicatorType.Ghost);
            ghostIndicator.Hide();

            currentStage = 0;
        }

        private Space hoveredSpace;
        private Vector2Int lockedTargetSpace;
        private Vector2Int currDir;

        public bool canUndo => currentStage == 1;

        public void Undo()
        {
            currentStage--;
            ghostIndicator.Hide();
            AOEIndicator?.Hide();
            pc.DefaultInitializeInput(leapStrike);
            spaceIndicator.Show();
            pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Leap");
        }

        public virtual void OnMouseDown(Vector2 pos)
        {
            
        }

        public virtual void OnMouseUp(Vector2 pos)
        {   
            if (currentStage == 0)
            {
                Space s = hoveredSpace;
                leapStrike.TargetSpace(s.boardPosition);
                lockedTargetSpace = s.boardPosition;
                currentStage++;

                ghostIndicator.MoveIndicator(s.boardPosition);
                ghostIndicator.Show();

                AOEIndicator = (AOEBuilderIndicator) pc.im.GetIndicatorOfType("AOE", IndicatorType.AOEBuilder);
                leapStrike.TargetDirection(new Vector2Int(1, 0));
                leapStrike.CreateBits();

                AOEIndicator.Reset();
                AOEIndicator.ResetRotation();
                AOEIndicator.Show();
                
                AOEHit aoe = (AOEHit) leapStrike.Bits[2];
                foreach (Vector2Int boardLoc in aoe.TargetSpaces)
                {
                    AOEIndicator.AddSpace(boardLoc - leapStrike.Destination);
                }
                AOEIndicator.BuildIndicator();
                AOEIndicator.MoveIndicator(BattleField.Instance.BoardToWorldSpace(lockedTargetSpace));
                AimBasedOnInput(pc.mousePosAction.ReadValue<Vector2>());
                
                pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Strike");
                return;
            } 
            else if (currentStage == 1)
            {
                SimpleAction toAdd = leapStrike.Copy();
                ((SpaceTarget) toAdd).TargetSpace(lockedTargetSpace);
                ((AxialAiming) toAdd).TargetDirection(currDir);

                pc.AddAction(toAdd); 
                pc.im.HideAll();

                pc.DefaultInitializeInput(leapStrike);
                spaceIndicator.Show();
                currentStage = 0;     
                pc.PlayerCanvas.inputInfo.SetText("<sprite name=\"LeftClick\"> Leap");          
            }     
        }
        public virtual void OnMouseMove(Vector2 pos)
        {
            if (currentStage == 0)
            {
                Space s = pc.RaycastSpace(pos);
                if (s == null) return;
                if (!BattleField.InRange(leapStrike.TargetRange, s.boardPosition, pc.AssignedCharacter.ghost.BoardPosition))
                {
                    s = SpaceClosestToCursorInRange(pos);
                    if (s == null) return;
                }
                hoveredSpace = s;
                spaceIndicator.MoveIndicator(s.gameObject.transform.position);
            }
            else if (currentStage == 1)
            {
                AimBasedOnInput(pos);
            }
                
        }

        protected void AimBasedOnInput(Vector2 pos)
        {
            Vector3 playerPos = BattleField.Instance.BoardToWorldSpace(lockedTargetSpace);
            currDir = pc.RayCastAxialDirection(pos, playerPos);
            AOEIndicator.ResetRotation();
            float rot = BattleField.HexRotations.TryGetValue(currDir, out var r) ? r : 0f;
            AOEIndicator.RotateAround(playerPos, rot); 
        }

        protected Space SpaceClosestToCursorInRange(Vector2 pos)
        {
            Vector2Int origin = pc.AssignedCharacter.ghost.BoardPosition;
            Space closestSpace = null;
            float closestDistance = float.PositiveInfinity;

            foreach (Vector2Int offset in BattleField.Instance.GetAreaOfEffect(leapStrike.TargetRange))
            {
                Space candidate = BattleField.Instance.SpaceAt(origin + offset);
                if (candidate == null) continue;

                Vector3 screenPosition = pc.PlayerCamera.main.WorldToScreenPoint(candidate.gameObject.transform.position);
                if (screenPosition.z < 0f) continue;

                float distance = ((Vector2)screenPosition - pos).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestSpace = candidate;
                }
            }

            return closestSpace;
        }

        public virtual void OnAltUp(Vector2 pos)
        {
            
        }

        public virtual void OnAltDown(Vector2 pos)
        {
            
        }

        public virtual void InitializeInput()
        {
            pc.DefaultInitializeInput(leapStrike);
        }

        public virtual void HideIndicators()
        {
            pc?.im.Hide("Default");
            spaceIndicator?.Hide();
        }

        public void Enter() {}
        public void Exit() {}
            

    }
}


