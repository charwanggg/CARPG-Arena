using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public abstract class Summon : MonoBehaviour, ITargetable
{
    public int? DuelID { get; private set; }
    public void AssignDuelID(int id) => DuelID = id;
    public Actor Owner {get; protected set;}
    public int HP {get; protected set; }
    public int MaxHP {get; protected set; }
    public Vector2Int BoardPosition {get; protected set; }
    public Transform ObjectTransform => this.transform;
    public event System.Action<int, int, int> OnHealthChanged;
    public event System.Action OnDeath; 
    public bool canMove {get; private set;}

    public virtual void Initialize(Actor o, int health)
    {
        Owner = o;
        HP = health;
        MaxHP = health;
        DuelManager.Instance?.RegisterBoardEntity(this);
    }

    public virtual bool IsObstacleTo(IBoardEntity entity)
    {
        return true;
    }

    public virtual Vector3 GetModelCenter()
    {
        Renderer modelRenderer = GetComponentInChildren<Renderer>();
        return modelRenderer != null ? modelRenderer.bounds.center : ObjectTransform.position;
    }

    public bool IsGhosted {get; protected set; }
    public virtual void Spawn(Vector2Int boardLoc)
    {
        BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = this;
        this.transform.position = BattleField.Instance.BoardToWorldSpace(boardLoc);
    }
    public virtual void VisuallySpawn()
    {
        ObjectTransform.gameObject.SetActive(true);
    }

    public virtual void MoveTo(Vector2Int boardLoc, out string info)
    {
        BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = null;
        BoardPosition = boardLoc;
        BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = this;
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
        HP = Mathf.Clamp(HP - damage, 0, MaxHP);
        if (HP <= 0)
        {
            Destroy();
        }
        return damage;
    } 
    public void Destroy()
    {
        DuelManager.Instance?.UnregisterBoardEntity(this);
        BattleField.Instance.SpaceAt(BoardPosition).onThisSpace = null;
        StartCoroutine(WaitBeforeDestroy());
    }

    private IEnumerator WaitBeforeDestroy()
    {
        this.gameObject.SetActive(false);
        yield return new WaitForSeconds(1f);
        Destroy(this.gameObject);
    }

    private void OnDestroy()
    {
        DuelManager.Instance?.UnregisterBoardEntity(this);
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
