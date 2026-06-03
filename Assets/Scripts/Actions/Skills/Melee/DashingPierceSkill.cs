using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class DashingPierceSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationData animData;
    [SerializeField] public DashParticles dashParticles;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Dashing Pierce";
    public float stacks { get; private set; }
    public SimpleAction GetSkillAction(IWeapon weaponObj)
    {
        return new DashingPierce(weaponObj, this);
    }

    private class DashingPierce : SimpleAction, AxialAiming, SpaceTarget, RectangleAOE, Movement
    {
        private readonly DashingPierceSkill skillObj;
        private readonly IWeapon weaponObj;
        public override string Name => skillObj.SkillName;
        public override GameObject Token => skillObj.SkillToken;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public override int ActionCost => 3;
        public override int STMCost => 25;
        public override int TargetRange => weaponObj.Range;
        public override bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(1, ((Hero)Actor).MoveSpeed * 2);
        private int damage => weaponObj.ATK + ((Hero)Actor).SPD;
        public override string Description
        {
            get
            {
                StringBuilder desc = new StringBuilder();
                desc.AppendLine("");
                return desc.ToString();
            }
        }
        public int spacesLeft
        {
            get
            {
                int used = Mathf.Max(0, (path.Count) - 1);
                return Mathf.Max(0, dashRange - used);
            }
        }
        public override IActor Actor { get; }
        private List<Vector2Int> _path;
        private List<IActionBit> _bits;
        private int dashRange;
        private Vector2Int targetDirection;
        private Vector2Int targetSpace;
        public Vector2Int Destination => targetSpace;
        public List<Vector2Int> path => _path ?? new List<Vector2Int> { Actor.BoardPosition };

        internal DashingPierce(IWeapon wObj, DashingPierceSkill skObj)
        {
            Actor = wObj.Owner;
            weaponObj = wObj;
            skillObj = skObj;
            dashRange = Mathf.Max(2, (((Hero)Actor).SPD / 5) * 2);
            _path = new List<Vector2Int> { Actor.BoardPosition };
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

        private void CreateBits()
        {
            _bits = new List<IActionBit>();

            Vector2Int location = Actor.ghost.BoardPosition;
            AOEHit hb = new AOEHit()
            {
                Actor = Actor,
                Damage = damage,
            };
            _bits.Add(hb);

            while (location != targetSpace)
            {
                location += targetDirection;
                _bits.Add(new MoveBit(Actor, location));
                hb.AddSpace(location);
            }
        }

        public void TargetDirection(Vector2Int dir)
        {
            targetDirection = dir;
            // CreateBits();
        }

        public void TargetSpace(Vector2Int coords)
        {
            Vector2 dir = (coords - Actor.ghost.BoardPosition);
            int dist = Mathf.RoundToInt(dir.magnitude);
            dir.Normalize();
            if (Mathf.RoundToInt(dir.x) == targetDirection.x && Mathf.RoundToInt(dir.y) == targetDirection.y)
            {
                targetSpace = coords;
                CreateBits();
                Actor.ghost.MoveTo(targetSpace);
            }
        }
        public override IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                IgnoreUnits buff = new IgnoreUnits();
                Actor.ReceiveBuff(buff);
                Actor.CharAnimator.PlayAnim(CharacterAnimator.PickClip(skillObj.animData, weaponObj));
                yield return new WaitForSeconds(0.45f);
               

                // move to destination
                skillObj.dashParticles.StartPlaying(Actor.ObjectTransform);
                AOEHit hb = (AOEHit) Bits[0];
                Debug.Log("Movebits" + Bits.Count);
                for (int i = 1; i < Bits.Count; i++)
                {
                    MoveBit moveBit = (MoveBit) Bits[i];
                    string info;

                    Vector2Int startLoc = Actor.BoardPosition;
                    Vector3 start = Actor.ObjectTransform.position;
                    Vector3 end = BattleField.Instance.BoardToWorldSpace(moveBit.destination);

                    moveBit.Resolve(out info);
                    if (info == "fail")
                    {
                        yield break;
                    }

                    float duration = 0.05f;
                    float elapsed = 0f;
                    while (elapsed < duration)
                    {
                        float t = elapsed / duration;
                        Actor.ObjectTransform.position = Vector3.Lerp(start, end, t);
                        elapsed += Time.deltaTime;
                        yield return null;
                    }
                    hb.HitOn(startLoc, out info);
                    if (info == "hit")
                    {
                        weaponObj.TriggerHitVFX(BattleField.Instance.BoardToWorldSpace(startLoc) + new Vector3(0, 1.4f, 0));
                    }
                    Debug.Log(info + startLoc);
                    Actor.ObjectTransform.position = end;
                }
                Actor.RemoveBuff(buff);
                skillObj.dashParticles.StopPlaying();
            }
        }

        public override SimpleAction Copy()
        {
            DashingPierce ret = new DashingPierce(weaponObj, skillObj);
            // ret.TargetDirection(targetDirection);
            // ret.TargetSpace(targetSpace);
            return ret;
        }

        public override bool isInputComplete => targetSpace != null;
        private PlayerController pc;

        public override IInputHandler GetInputHandler()
        {
            return new DashingPierceInput(this);
        }
        public override void InitializeInput(PlayerController pc)
        {
            //pc.DefaultInitializeInput(this);
        }
    }

    private class DashingPierceInput : IInputHandler
    {
        private AxialAiming action;
        private SpaceTarget spaceTarget;
        private PlayerController pc;
        public DashingPierceInput(DashingPierce action)
        {
            this.action = action as AxialAiming;
            spaceTarget = action as SpaceTarget;   
        }

        SquareIndicator AOEIndicator;
        SquareIndicator SpaceIndicator;
        public void SetController(PlayerController c)
        {
            pc = c;
            AOEIndicator = (SquareIndicator) pc.im.GetIndicatorOfType("AOE", IndicatorType.Hex);
            AOEIndicator.Show();
            AOEIndicator.UnlockSquare();
            SpaceIndicator = (SquareIndicator) pc.im.GetIndicatorOfType("SpaceTarget", IndicatorType.Hex);
            SpaceIndicator.Show();   
        }

        public virtual void OnMouseDown(Vector2 pos)
        {
            
        }

        private Vector2Int currDir;
        private Vector2Int currSpace;
        
        public virtual void OnMouseMove(Vector2 pos)
        {
            //Try Hover
            currDir = pc.RayCastCardinalDirection(pos, pc.AssignedCharacter.ghost.transform.position);
            
            Space hoverSpace = pc.RaycastSpace(pos);
            if (hoverSpace != null)
            {
                Vector2 dir = hoverSpace.boardPosition - pc.AssignedCharacter.BoardPosition;
                float mag =  Vector2.Dot(dir, currDir);
                Vector2Int actualPos = pc.AssignedCharacter.ghost.BoardPosition + currDir * Mathf.RoundToInt(mag);
                currSpace = actualPos;
                SpaceIndicator.IndicateSquare(BattleField.Instance.BoardToWorldSpace(actualPos), 1f);
            }
                
            Vector3 playerPos = pc.AssignedCharacter.ghost.transform.position;

            if (action is RectangleAOE rect)
            {
                Vector2Int size = rect.Size;
                Vector3 position = playerPos + Vector3.right * (size.y / 2f * BattleField.Instance.meter - BattleField.Instance.meter * 0.5f);
                AOEIndicator.SquareResetRotation();
                AOEIndicator.UnlockSquare();
                AOEIndicator.IndicateSquare(position, new Vector3(size.y, 0, size.x));
                switch ((currDir.x, currDir.y))
                {
                    case (0, 1): AOEIndicator.SquareRotateAround(playerPos, 0); break;
                    case (-1, 0): AOEIndicator.SquareRotateAround(playerPos, 90);break;
                    case (0, -1): AOEIndicator.SquareRotateAround(playerPos, 180); break;
                    case (1, 0): AOEIndicator.SquareRotateAround(playerPos, 270); break;
                    default: break;
                }
            }
        }

        public virtual void OnMouseUp(Vector2 pos)
        {   
            action.TargetDirection(currDir);
            spaceTarget.TargetSpace(currSpace);
            //pc.PlayerLocksInHovered();
            AOEIndicator.LockSquare();
        }

        public virtual void OnAltUp(Vector2 pos)
        {
            
        }


        public virtual void OnAltDown(Vector2 pos)
        {
            
        }

        public void Enter() {}
        public void Exit() {}
    }

    private class IgnoreUnits : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        private IActor afflictedCharacter;
        System.Action<object> buffRemover;
        public IgnoreUnits()
        {
        }

        public override bool isType(BuffType t)
        {
            return t == BuffType.Ghost;
        }

        public override float getModifierOfType(BuffType t)
        {
            if (t == BuffType.Ghost)
            {
                return -10f;
            }
            return 0f;
        }

        public override void OnApply(IActor c)
        {
            afflictedCharacter = c;
        }

        public override void OnTrigger()
        {
        }

        public override void OnRemove()
        {
        }
    }
}

