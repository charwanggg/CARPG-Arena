using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.VFX;

public class DashingPierceSkill : MonoBehaviour, ISkillObj
{
    [SerializeField] public AnimationClip animClip;
    [SerializeField] public VisualEffect SlashVFX;
    [SerializeField] public VisualEffect HitVFX;
    [SerializeField] public GameObject SkillToken;
    public string SkillName => "Dashing Pierce";
    public float stacks { get; private set; }

    private void Awake()
    {
        if (SlashVFX != null) { SlashVFX.enabled = false; }
        if (HitVFX != null) { HitVFX.enabled = false; }
    }

    public IAction GetSkillAction(IWeapon weaponObj)
    {
        return new DashingPierce(weaponObj, SkillToken, this);
    }

    private class DashingPierce : IAction, Movement, MovementAim
    {
        private readonly DashingPierceSkill skillObj;
        private readonly IWeapon weaponObj;
        public string Name => skillObj.SkillName;
        public GameObject Token => skillObj.SkillToken;
        public WeaponData WeaponData => weaponObj.WeaponInfo;
        public int ActionCost => 3;
        public int STMCost => 25;
        public int TargetRange => weaponObj.WeaponInfo.Range;
        public bool IsAttack => true;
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
        public Vector2Int Destination => path.Last();
        public List<Vector2Int> path => _path ?? new List<Vector2Int> { Actor.BoardPosition };

        internal DashingPierce(IWeapon wObj, GameObject t, DashingPierceSkill skObj)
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

            // Move to destination
            if (path.Count > 1)
            {
                _bits.Add(new MoveBit(Actor, Destination));
            }

            HashSet<ICharacter> targets = new HashSet<ICharacter>();
            for (int i = 1; i < path.Count; i++)
            {
                Vector2Int pos = path[i];
                IBoardEntity occupant = BattleField.Instance.Board[pos.x, pos.y].onThisSpace;
                if (occupant != null && occupant is ICharacter c && c.TeamID != ((Hero)Actor).TeamID)
                {
                    targets.Add(c);
                }
            }

            foreach (ICharacter target in targets)
            {
                IHitBit hb = new SingleTargetHit
                {
                    Actor = Actor,
                    Target = target,
                    Damage = weaponObj.ATK,
                    Range = new Vector2Int(99, 99)
                };
                _bits.Add(hb);
            }
        }

        public IEnumerator ResolveCoroutine
        {
            get
            {
                Actor.ConsumeSTM(STMCost);
                //AnimationClip clip = skillObj.animClip != null ? skillObj.animClip : weaponObj.BasicAttackAnimation;
                //Actor.CharAnimator.PlayAnim(clip);

                // move to destination
                if (path.Count > 1)
                {
                    MoveBit moveBit = new MoveBit(Actor, Destination);
                    string info;
                    moveBit.Resolve(out info);

                    Vector3 start = Actor.ObjectTransform.position;
                    Vector3 end = BattleField.BoardToWorldSpace(Destination);
                    float duration = 0.25f;
                    float elapsed = 0f;
                    while (elapsed < duration)
                    {
                        float t = elapsed / duration;
                        Actor.ObjectTransform.position = Vector3.Lerp(start, end, t);
                        elapsed += Time.deltaTime;
                        yield return null;
                    }
                    Actor.ObjectTransform.position = end;
                }

                if (skillObj.SlashVFX != null)
                {
                    skillObj.SlashVFX.enabled = true;
                    skillObj.SlashVFX.transform.position = Actor.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                    skillObj.SlashVFX.Play();
                }

                // resolve hits on passed enemies
                foreach (IActionBit bit in Bits.Where(b => b is IHitBit))
                {
                    string info;
                    bit.Resolve(out info);

                    if (info == "hit" && skillObj.HitVFX != null)
                    {
                        IHitBit hb = (IHitBit)bit;
                        skillObj.HitVFX.enabled = true;
                        //skillObj.HitVFX.transform.position = hb.Target.ObjectTransform.position + new Vector3(0, 1.4f, 0);
                        skillObj.HitVFX.Play();
                    }
                }
            }
        }

        public IAction Copy()
        {
            DashingPierce ret = new DashingPierce(weaponObj, Token, skillObj);
            ret.PathTo(Destination);
            return ret;
        }

        public bool isInputComplete => Destination != Actor.BoardPosition;

        public void HandleInput(PlayerController pc)
        {
            pc.HandleMovementInput(this);
        }
        public void InitializeInput(PlayerController pc)
        {
            pc.DefaultInitializeInput(this);
        }

        public Vector2Int PathTo(Vector2Int v)
        {
            Vector2Int start = ((Hero)Actor).ghost.BoardPosition;
            Vector2Int delta = v - start;

            // must be straight line
            if (delta.x != 0 && delta.y != 0)
            {
                _path = new List<Vector2Int> { start };
                _bits = null;
                return start;
            }

            int stepX = System.Math.Sign(delta.x);
            int stepY = System.Math.Sign(delta.y);
            int dist = Mathf.Abs(delta.x) + Mathf.Abs(delta.y);
            int limit = Mathf.Min(dist, dashRange);

            List<Vector2Int> newPath = new List<Vector2Int> { start };
            Vector2Int lastValid = start;
            for (int i = 1; i <= limit; i++)
            {
                Vector2Int pos = start + new Vector2Int(stepX * i, stepY * i);
                if (!BattleField.Instance.withinBounds(pos))
                {
                    break;
                }
                newPath.Add(pos);
                if (BattleField.Instance.WithinBounds(pos))
                {
                    lastValid = pos;
                }
            }

            // truncate path to last valid landing space
            int lastIndex = newPath.IndexOf(lastValid);
            if (lastIndex >= 0)
            {
                newPath = newPath.Take(lastIndex + 1).ToList();
            }

            _path = newPath;
            _bits = null;
            return lastValid;
        }

        public Vector2Int Clear()
        {
            _path = new List<Vector2Int> { Actor.BoardPosition };
            _bits = null;
            return Actor.BoardPosition;
        }
    }
}
