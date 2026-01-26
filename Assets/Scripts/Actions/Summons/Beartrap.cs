using System;
using System.Collections;
using UnityEngine;

public class Beartrap : Summon
{

    private int damage;
    public override bool IsObstacleTo(IBoardEntity entity)
    {
        if (entity is ICharacter c)
        {
            Debug.Log("NOT AN OBSTACLE");
            return c.TeamID == owner.TeamID;
        } 
        else if (entity is Summon s)
        {
            return s.owner.TeamID == owner.TeamID;
        }
        return true;
    }
    public void InitializeBeartrap(ICharacter o, int health, int dmg)
    {
        base.Initialize(o, health);
        damage = dmg;
    }

    System.Action<IBoardEntity> TriggerAction;
    public override void Spawn(Vector2Int boardLoc)
    {
        BoardPosition = boardLoc;
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = this;
        this.transform.position = BattleField.BoardToWorldSpace(owner.BoardPosition);
        StartCoroutine(SpawnCoroutine(this.transform, owner.BoardPosition, boardLoc));
        TriggerAction = (be) => TriggerTrap(be);
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].OnEnterEvent += TriggerAction;
        
    }

    public IEnumerator SpawnCoroutine(Transform transform, Vector2Int s, Vector2Int e)
    {
        Vector3 start = BattleField.BoardToWorldSpace(s) + Vector3.up * 0.5f;
        Vector3 end   = BattleField.BoardToWorldSpace(e) + Vector3.up * 0.5f;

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
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].OnEnterEvent -= TriggerAction;
        base.MoveTo(boardLoc, out info);
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].OnEnterEvent += TriggerAction;
    }

    public void TriggerTrap(IBoardEntity be)
    {
        if (be is ITargetable target)  {
            IHitBit hb = new SingleTargetHit()
            {
                Actor = owner,
                Damage = damage ,
                Range = new Vector2Int(10000, 10000),
                Target = target
            };
            ActionImmobilize im = new ActionImmobilize();

            string info;
            hb.Resolve(out info);
            if (target is ICharacter c)
            {
                c.ReceiveBuff(im);
            }
        }
        Destroy();
    }

    private class ActionImmobilize : IBuff
    {
         public GameObject Icon { get; }
        public bool isType(BuffType t)
        {
            return t == BuffType.Immobilize;
        }
        public float getModifierOfType(BuffType t)
        {
            return 0f;
        }
        public bool IsBuff => false;
        private System.Action<IResolvable> OnEnd;
        private ICharacter appliedChar;
        public ActionImmobilize()
        {
        }
        public void OnApply(ICharacter c)
        {
            appliedChar = c;
            c.OnTurnStart += OnTrigger;
            OnEnd = (r) => {
                if (r is IAction)
                {
                    Remove();
                }
            };
            DuelManager.Instance.OnResolvable += OnEnd;
        }
        public void Remove()
        {
            appliedChar.RemoveBuff(this);
            DuelManager.Instance.OnResolvable -= OnEnd;
        }

        public void OnTrigger()
        {
            
        }
    }
}