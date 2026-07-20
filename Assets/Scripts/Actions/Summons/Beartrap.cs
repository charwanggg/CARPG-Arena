using System;
using System.Collections;
using UnityEngine;

public class Beartrap : Summon
{

    private int damage;
    public override bool IsObstacleTo(IBoardEntity entity)
    {
        if (entity is Actor c)
        {
            Debug.Log("NOT AN OBSTACLE");
            return c.TeamID == Owner.TeamID;
        } 
        else if (entity is Summon s)
        {
            return s.Owner.TeamID == Owner.TeamID;
        }
        return true;
    }
    public void InitializeBeartrap(Actor o, int health, int dmg)
    {
        base.Initialize(o, health);
        damage = dmg;
    }

    System.Action<IBoardEntity> TriggerAction;
    public override void Spawn(Vector2Int boardLoc)
    {
        BoardPosition = boardLoc;
        BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = this;
        this.transform.position = BattleField.Instance.BoardToWorldSpace(Owner.BoardPosition);
        StartCoroutine(SpawnCoroutine(this.transform, Owner.BoardPosition, boardLoc));
        TriggerAction = (be) => TriggerTrap(be);
        BattleField.Instance.SpaceAt(BoardPosition).OnEnterEvent += TriggerAction;
        
    }

    public IEnumerator SpawnCoroutine(Transform transform, Vector2Int s, Vector2Int e)
    {
        Vector3 start = BattleField.Instance.BoardToWorldSpace(s) + Vector3.up * 0.5f;
        Vector3 end   = BattleField.Instance.BoardToWorldSpace(e) + Vector3.up * 0.5f;

        float time = 1f;
        float elapsed = 0f;

        // Custom gravity (tweak this to taste)
        float gravity = -20f;

        // Horizontal velocity (XZ plane)
        Vector3 horizontalDisplacement = new Vector3(
            end.x - start.x,
            0f,
            end.z - start.z
        );
        Vector3 horizontalVelocity = horizontalDisplacement / time;

        // Vertical velocity needed to land exactly at end.y
        float verticalVelocity =
            (end.y - start.y - 0.5f * gravity * time * time) / time;

        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;

        while (elapsed < time)
        {
            float dt = Time.deltaTime;
            elapsed += dt;

            velocity += Vector3.up * gravity * dt;
            transform.position += velocity * dt;

            yield return null;
        }

        // Snap cleanly to final position
        transform.position = end;
    }

    public override void MoveTo(Vector2Int boardLoc, out string info)
    {
        BattleField.Instance.SpaceAt(BoardPosition).OnEnterEvent -= TriggerAction;
        base.MoveTo(boardLoc, out info);
        BattleField.Instance.SpaceAt(BoardPosition).OnEnterEvent += TriggerAction;
    }

    public void TriggerTrap(IBoardEntity be)
    {
        if (be is ITargetable target)  {
            IHitBit hb = new SingleTargetHit()
            {
                ActionUser = Owner,
                Damage = damage ,
                Range = 10000,
                Target = target
            };
            ActionImmobilize im = new ActionImmobilize();

            string info;
            hb.Resolve(out info);
        }
        Destroy();
    }

    private class ActionImmobilize : Buff
    {
         public GameObject Icon { get; }
        public override bool isType(BuffType t)
        {
            return t == BuffType.Immobilize;
        }
        public override float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public override bool IsBuff => false;
        private System.Action<IResolvable> OnEnd;
        private Actor appliedChar;
        public ActionImmobilize()
        {
            Name = "Beartrap Immobilize";
        }
        public override void OnApply(Actor c)
        {
            appliedChar = c;
            c.OnTurnStart += OnTrigger;
            OnEnd = (r) => {
                if (r is SimpleAction)
                {
                    OnRemove();
                }
            };
            DuelManager.Instance.OnResolvable += OnEnd;
        }
        public override void OnRemove()
        {
            appliedChar.RemoveBuff(this);
            DuelManager.Instance.OnResolvable -= OnEnd;
        }

        public override void OnTrigger()
        {
            
        }
    }
}

