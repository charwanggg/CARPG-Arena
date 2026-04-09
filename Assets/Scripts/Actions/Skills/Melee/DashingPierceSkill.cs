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
    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new DashingPierce(weaponObj, this);
    }

    private class DashingPierce : IAction, CardinalAiming, SpaceTarget, RectangleAOE, Movement
    {
        private readonly DashingPierceSkill skillObj;
        private readonly IWeapon weaponObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 3;
        public int STMCost => 25;
        public int TargetRange => weaponObj.Range;
        public bool IsAttack => true;
        public Vector2Int Size => new Vector2Int(1, ((Hero)Actor).MoveSpeed * 2);
        private int damage => weaponObj.ATK + ((Hero)Actor).SPD;
        public string Description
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
        public ICharacter Actor { get; private set; }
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
            Vector2 dir = (coords - Actor.BoardPosition);
            int dist = Mathf.RoundToInt(dir.magnitude);
            dir.Normalize();
            if (Mathf.RoundToInt(dir.x) == targetDirection.x && Mathf.RoundToInt(dir.y) == targetDirection.y)
            {
                targetSpace = coords;
                CreateBits();
                pc.ghost.MoveTo(targetSpace);
            }
        }
        public IEnumerator ResolveCoroutine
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
                    Vector3 end = BattleField.BoardToWorldSpace(moveBit.destination);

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
                        weaponObj.TriggerHitVFX(BattleField.BoardToWorldSpace(startLoc) + new Vector3(0, 1.4f, 0));
                    }
                    Debug.Log(info + startLoc);
                    Actor.ObjectTransform.position = end;
                }
                Actor.RemoveBuff(buff);
                skillObj.dashParticles.StopPlaying();
            }
        }

        public IAction Copy()
        {
            DashingPierce ret = new DashingPierce(weaponObj, skillObj);
            // ret.TargetDirection(targetDirection);
            // ret.TargetSpace(targetSpace);
            return ret;
        }

        public bool isInputComplete => targetSpace != null;
        private PlayerController pc;

        public IInputHandler GetInputHandler()
        {
            return null;
        }
        public void HandleInput(PlayerController pc)
        {
            this.pc = pc;
            pc.HandleCardinalDirectionAim(this);
            pc.HandleSpaceSelection(this);            
        }
        public void InitializeInput(PlayerController pc)
        {
            //pc.DefaultInitializeInput(this);
        }
    }

    private class IgnoreUnits : Buff
    {
        public GameObject Icon { get; }
        public override bool IsBuff => true;
        private ICharacter afflictedCharacter;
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

        public override void OnApply(ICharacter c)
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
