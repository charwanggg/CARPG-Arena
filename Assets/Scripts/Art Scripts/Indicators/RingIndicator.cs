using System.Collections;
using UnityEngine;

public class RingIndicator : Indicator
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Material blue;
    [SerializeField] private Material red;
    [SerializeField] private Transform ring;
    [SerializeField] private float normalSpinSpeed = 90f; // degrees/sec
    [SerializeField] private float downSpinSpeed = 30f;   // degrees/sec
    private float currentSpeed;
    private float speedLerpRate = 5f;
    private bool Locked;
    private bool isDown;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        float targetSpeed = isDown ? downSpinSpeed : normalSpinSpeed;

        currentSpeed = Mathf.Lerp(
            currentSpeed,
            targetSpeed,
            speedLerpRate * Time.deltaTime
        );

        ring.Rotate(
            Vector3.up,
            currentSpeed * Time.deltaTime,
            UnityEngine.Space.Self
        );
    }

    public void MoveIndicator(Vector2Int boardPosition)
    {
        if (current != null) return;
        this.transform.position = BattleField.Instance.BoardToWorldSpace(boardPosition);
    }
    
    public void MoveIndicator(Vector3 worldPosition)
    {
        if (current != null) return;
        this.transform.position = worldPosition;
    }   

    private Coroutine current;

    public void Down()
    {
        if (current != null)
        {
            StopCoroutine(current);
        }
        isDown = true;
        current = StartCoroutine(LowerRingCoroutine());
    }
    private bool hideAfterCoroutine;

    public override void Show()
    {
        hideAfterCoroutine = false;
        this.gameObject.SetActive(true);
    }
    public override void Hide()
    {
        if (current != null)
        {
            hideAfterCoroutine = true;
        } 
        else
        {
            this.gameObject.SetActive(false);
        }
    }

    public void Up()
    {
        if (current != null)
        {
            StopCoroutine(current);
        }
        isDown = false;
        if (this.gameObject.activeSelf)
        {
            current = StartCoroutine(RaiseRingCoroutine());
        }
        else
        {
            ring.localPosition = Vector3.zero;
        }
        
    }
    private IEnumerator LowerRingCoroutine()
    {
        float moveDuration = 0.1f;
        Vector3 startPos = ring.localPosition;
        
        Vector3 ringDownPosition = - Vector3.up * 0.1f;

       
        float elapsed = 0f;
        
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            ring.localPosition = Vector3.Lerp(
                startPos,
                ringDownPosition,
                elapsed / moveDuration
            );

            yield return null;
        }

        ring.localPosition = ringDownPosition;
        current = null;
    }

    private IEnumerator RaiseRingCoroutine()
    {
        float moveDuration = 0.1f;
        Vector3 startPos = ring.localPosition;
        Vector3 ringUpPosition = Vector3.zero;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            ring.localPosition = Vector3.Lerp(
                startPos,
                ringUpPosition,
                elapsed / moveDuration
            );

            yield return null;
        }

        ring.localPosition = ringUpPosition;
        yield return new WaitForSeconds(0.1f);
        if (hideAfterCoroutine) this.gameObject.SetActive(false);
        current = null;
    }
    public void SetColor(IndicatorColor color)
    {
        Renderer rend = this.GetComponentInChildren<Renderer>();
        switch (color)
        {
            case IndicatorColor.Blue:
                rend.materials[0] = blue;
                break;
            case IndicatorColor.Red:
                rend.materials[0] = red;
                break;
            default: break;
        }
    }

    public override void Reset()
    {
        
    }

}