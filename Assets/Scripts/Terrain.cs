using UnityEngine;

public class Terrain : MonoBehaviour, IBoardEntity
{
    public int? DuelID { get; private set; }
    public void AssignDuelID(int id) => DuelID = id;
    public Vector2Int BoardPosition { get; private set; }
    public Transform ObjectTransform => transform;
    public Vector3 GetModelCenter()
    {
        return this.transform.position;
    }
    public bool IsGhosted => false;
    public bool canMove => false;
    public bool IsObstacleTo(IBoardEntity entity)
    {
        return true;
    }
    public void Spawn(Vector2Int boardLoc)
    {
        BoardPosition = boardLoc;
        transform.position = BattleField.Instance.BoardToWorldSpace(boardLoc);
    }

    public void VisuallySpawn()
    {
        ObjectTransform.gameObject.SetActive(true);
    }

    public void MoveTo(Vector2Int boardLoc, out string info)
    {
        info = "fail";
    }

    public void FaceTransform(Transform t)
    {
        // Do nothing
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
