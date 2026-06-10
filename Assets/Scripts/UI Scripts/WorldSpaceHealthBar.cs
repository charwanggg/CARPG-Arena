using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class WorldSpaceHealthBar : MonoBehaviour
{
    [SerializeField] private Vector3 worldOffset = new Vector3(0, 2.4f, 0);
    [Header ("Big Bar")] 
    public TextMeshProUGUI nametext;
    public GameObject BigBarContainer;
    public Slider BigHPRedSlider;
    public Slider BigHPWhiteSlider;
    public Slider BigPoiseSlider;
    public Slider BigSTMSlider;
    public TextMeshProUGUI actionCountText;

    public AnimationCurve curve;

    [Header("Small Bar")]
    public GameObject SmallBarContainer;
    public Slider HPRedSlider;
    public Slider HPWhiteSlider;
    

    public IActor AssignedCharacter;
    private GameObject currCamera;
    private float lastSetActive;
    private Camera uiCamera;
    private Camera mainCamera;
    private RectTransform rt;
    private RectTransform canvasRect;
    void Start()
    {
        
    }
    public void Initialize(IActor c, Camera maincam, Camera uicam, RectTransform rect)
    {
        AssignedCharacter = c;
        uiCamera = uicam;
        mainCamera = maincam;
        rt = GetComponent<RectTransform>();
        canvasRect = rect;

        c.OnHealthChanged += (a, b, c) => UpdateSmallHPSlider();
        c.OnHealthChanged += (a, b, c) => UpdateBigHPSlider();
        c.OnPoiseChanged += (a) => UpdateBigPoiseSlider();
        c.OnSTMChanged += (a) => UpdateBigSTMSlider();
        c.OnActionCountChanged += (before, after) => {actionCountText.text = after.ToString();};
        UpdateBigHPSlider();
        UpdateSmallHPSlider();
        UpdateBigPoiseSlider();
        UpdateBigSTMSlider();
        ToggleTo(false);
        nametext.text = c.Name;
        actionCountText.text = c.ActionCount.ToString();
    }
    // Update is called once per frame
    void Update()
    {

        //if (Time.time > lastSetActive + 2f) SetHealthBarActive(false);
        // if (currCamera == null || !currCamera.activeSelf)
        // {
        //     currCamera = GameObject.FindGameObjectWithTag("PlayerCamera");
        //     if (currCamera == null)
        //     {
        //         return;
        //     }            
        // } 
        // this.transform.position = AssignedCharacter.ObjectTransform.position + Vector3.up * 2.4f;
        // this.transform.forward = currCamera.transform.GetChild(0).forward;
    }

    void LateUpdate()
    {
        if (!uiCamera.gameObject.activeSelf) {return ;}
        Vector3 ViewportPosition = mainCamera.WorldToViewportPoint(AssignedCharacter.ObjectTransform.position + worldOffset);

        // Hide if behind camera
        // if (screenPos.z < 0)
        // {
        //     gameObject.SetActive(false);
        //     return;
        // }
        // RectTransformUtility.ScreenPointToLocalPointInRectangle(
        //     canvasRect,
        //     screenPos,
        //     uicamera,
        //     out Vector2 localPoint
        // );
        Vector2 localPoint =new Vector2(
        ((ViewportPosition.x * canvasRect.sizeDelta.x)-(canvasRect.sizeDelta.x*0.5f)),
        ((ViewportPosition.y * canvasRect.sizeDelta.y)-(canvasRect.sizeDelta.y*0.5f)));


        gameObject.SetActive(true);
        rt.anchoredPosition = localPoint;
    }

    public void ToggleTo(bool toggleToBig)
    {

        BigBarContainer.SetActive(toggleToBig);
        SmallBarContainer.SetActive(!toggleToBig);

        // if (scaleCoroutine != null)
        // {
        //     StopCoroutine(scaleCoroutine);
        //     scaleCoroutine = null;
        // }

        // if (toggleToBig)
        // {
        //     scaleCoroutine = StartCoroutine(ScaleCoroutine());
        // }
    }

    private Coroutine whiteBarCoroutine;
    private Coroutine bigWhiteBarCoroutine;
    public void UpdateSmallHPSlider()
    {
        if (whiteBarCoroutine != null)
        {
            StopCoroutine(whiteBarCoroutine);
        }
        whiteBarCoroutine = StartCoroutine(LerpWhiteSlider(HPWhiteSlider));
        StartCoroutine(LerpPrimarySlider(HPRedSlider));
    }

    public void UpdateBigHPSlider()
    {
        if (bigWhiteBarCoroutine != null)
        {
            StopCoroutine(bigWhiteBarCoroutine);
        }
        bigWhiteBarCoroutine = StartCoroutine(LerpWhiteSlider(BigHPWhiteSlider));
        StartCoroutine(LerpPrimarySlider(BigHPRedSlider));
    }

    public void UpdateBigPoiseSlider()
    {
        StartCoroutine(LerpPoiseSlider(BigPoiseSlider));
    }

    public void UpdateBigSTMSlider()
    {
        StartCoroutine(LerpSTMSlider(BigSTMSlider));
    }

    private IEnumerator LerpPoiseSlider(Slider slider)
    {
        float a = slider.value;
        float b = (float)AssignedCharacter.Poise / (float)AssignedCharacter.MaxPoise;
        float elapsed = 0f;
        float duration = 0.15f;
        slider.value = a;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            slider.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        slider.value = b;
    } 

    private IEnumerator LerpSTMSlider(Slider slider)
    {
        float a = slider.value;
        float b = (float)AssignedCharacter.STM / (float)AssignedCharacter.MaxSTM;
        float elapsed = 0f;
        float duration = 0.15f;
        slider.value = a;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            slider.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        slider.value = b;
    } 

    private IEnumerator LerpPrimarySlider(Slider slider)
    {
        float a = slider.value;
        float b = (float)AssignedCharacter.HP / (float)AssignedCharacter.MaxHP;
        float elapsed = 0f;
        float duration = 0.15f;
        slider.value = a;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            slider.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        slider.value = b; // Ensure it ends exactly at b 
        //UpdatePoiseSlider(playerID);
    }
    private IEnumerator LerpWhiteSlider(Slider slider)
    {
        float whiteDelay = 0.5f;
        while (whiteDelay > 0)
        {
            whiteDelay -= Time.deltaTime;
            yield return null;
        }

        float a = slider.value;
        float b = (float)AssignedCharacter.HP / (float)AssignedCharacter.MaxHP;
        slider.value = a;
        //yield return new WaitForSeconds(0.6f);
        while (slider.value > b)
        {
            slider.value -= 0.4f * Time.deltaTime;
            yield return null;
        }

        slider.value = b;
        whiteBarCoroutine = null;
    }
    private Coroutine scaleCoroutine;

    private IEnumerator ScaleCoroutine()
    {
        Vector3 start = Vector3.one * 0.85f;
        Vector3 target = Vector3.one;
        float elapsed = 0f;
        float duration = 0.35f;

        BigBarContainer.transform.localScale = start;
        
        while (elapsed < duration)
        {
            float t = elapsed / duration;
            if (curve != null)
            {
                t = curve.Evaluate(t);
            }

            BigBarContainer.transform.localScale = Vector3.Lerp(start, target, t);

            elapsed += Time.deltaTime;
            yield return null;
        }

        BigBarContainer.transform.localScale = target;
        scaleCoroutine = null;
    }

}
