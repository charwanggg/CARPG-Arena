using System.Collections;
using UnityEngine;

public class Space : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public IBoardEntity onThisSpace;
    public Vector2Int boardPosition;

    //No practical use in Runtime.
    public Terrain terrainOnThisSpace;
    public bool hasTerrain; //This is a flag for Battlefield to spawn terrain on this space.
    public IFieldCondition fieldCondition {get; private set;}
    [SerializeField] private GameObject DangerFlashObj;
    [SerializeField] private AnimationCurve animationCurve;
    public System.Action<IBoardEntity> OnEnterEvent;
    public System.Action<IBoardEntity> OnExitEvent;
    public bool Occupied;
    void Start()
    {
        normalScale = transform.localScale;
        normalPosition = transform.position;
    }
    private Vector3 normalScale;
    private Vector3 normalPosition;
    private bool punched;

    void Update()
    {
        // Always lerp toward target
        if (punched) {
            transform.localScale = Vector3.Lerp(
                transform.localScale,
                normalScale,
                Time.deltaTime * 6f
            );

            transform.position = Vector3.Lerp(
                transform.position,
                normalPosition,
                Time.deltaTime * 6f
            );

            // If we're very close and target is not normal, reset it
            if (Vector3.Distance(transform.localScale, normalScale) < 0.01f)
            {
                transform.localScale = normalScale;
                transform.position = normalPosition;
                punched = false;
            }
        }

        if (Input.GetKeyUp(KeyCode.B))
        {
            DangerFlash();
        }
        Occupied = onThisSpace != null;
    }
    private Coroutine dangerFlash;
    public void DangerFlash()
    {
        if (dangerFlash != null)
        {
            StopCoroutine(dangerFlash);
        }
        dangerFlash = StartCoroutine(DangerFlashCoroutine());
    }

    private IEnumerator DangerFlashCoroutine()
    {
        float elapsed = 0f;
        float duration = 0.75f;
        MeshRenderer renderer = DangerFlashObj.GetComponent<MeshRenderer>();
        Material m = renderer.material;

        while (elapsed <= duration)
        {
            float t = elapsed/duration;
            float mult = animationCurve.Evaluate(t);
            m.SetFloat("_Gradient_Mult", mult);
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    public void PunchScale(float multiplier)
    {
        transform.localScale = normalScale * multiplier;
        transform.position = new Vector3(transform.position.x, transform.position.y + 0.5f, transform.position.z);
        punched = true;
    }

    public void CalibrateTile()
    {
        onThisSpace = terrainOnThisSpace;
    }
    public void InitializeTile(Vector2Int bp, Vector3 pos)
    {
        boardPosition = bp;
        transform.position = pos;
    }

    public void ApplyFieldCondition(IFieldCondition fc)
    {
        fieldCondition = fc;
        fieldCondition.HandleApply(this);
    }
    public void RemoveFieldCondition()
    {
        fieldCondition.HandleRemove();
        fieldCondition = null;
    }

    public void OnEntityEnter(IBoardEntity c, Space from)
    {
        OnEnterEvent?.Invoke(c);
        fieldCondition?.HandleEnter(c, from);
    }

    public void OnEntityExit(IBoardEntity c, Space to)
    {
        OnExitEvent?.Invoke(c);
        fieldCondition?.HandleExit(c, to);
    }    
    
}