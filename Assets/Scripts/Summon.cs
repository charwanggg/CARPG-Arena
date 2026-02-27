using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public abstract class Summon : MonoBehaviour, ITargetable
{
    public ICharacter Owner {get; protected set;}
    public int HP {get; protected set; }
    public int MaxHealth {get; protected set; }
    public Vector2Int BoardPosition {get; protected set; }
    public Transform ObjectTransform => this.transform;

    public bool canMove {get; private set;}

    public virtual void Initialize(ICharacter o, int health)
    {
        Owner = o;
        HP = health;
        MaxHealth = health;
    }

    public virtual bool IsObstacleTo(IBoardEntity entity)
    {
        return true;
    }
    public bool IsGhosted {get; protected set; }
    public virtual void Spawn(Vector2Int boardLoc)
    {
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = this;
        this.transform.position = BattleField.BoardToWorldSpace(boardLoc);
    }
    public virtual void MoveTo(Vector2Int boardLoc, out string info)
    {
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = null;
        BoardPosition = boardLoc;
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = this;
        info = "success";
    }

    public int HandleGetsHit(HitInfo hit)
    {
        if (HP > 0)
        {
            TakeDamage(1);
        }
        return 1;
    }

    public int TakeDamage(int damage)
    {
        HP = Mathf.Clamp(HP - damage, 0, MaxHealth);
        if (HP <= 0)
        {
            Destroy();
        }
        return damage;
    } 
    public void Destroy()
    {
        BattleField.Instance.Board[BoardPosition.x, BoardPosition.y].onThisSpace = null;
        StartCoroutine(WaitBeforeDestroy());
    }

    private IEnumerator WaitBeforeDestroy()
    {
        this.gameObject.SetActive(false);
        yield return new WaitForSeconds(1f);
        Destroy(this.gameObject);
    }
    
    private Coroutine currRotation;
    public void FaceTransform(Transform t)
    {
        Vector3 dir = t.position - ObjectTransform.position;
        dir.y = 0f;
        if (currRotation != null)
        {
            StopCoroutine(currRotation);
        }
        currRotation = StartCoroutine(RotateTowardsDirection(dir));
    }    
    private float rotateSpeed = 360f;
    private IEnumerator RotateTowardsDirection(Vector3 direction)
    {
        Quaternion targetRot = Quaternion.LookRotation(direction) * Quaternion.Euler(0, -90f, 0);

        while (Quaternion.Angle(ObjectTransform.rotation, targetRot) > 0.1f)
        {
            ObjectTransform.rotation = Quaternion.RotateTowards(
                ObjectTransform.rotation,
                targetRot,
                rotateSpeed * Time.deltaTime
            );

            yield return null;
        }

        ObjectTransform.rotation = targetRot;
    }
}