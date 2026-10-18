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
    public TextMeshProUGUI poiseText;
    public TextMeshProUGUI healthText;

    public AnimationCurve curve;

    [Header("Small Bar")]
    public GameObject SmallBarContainer;
    public Slider HPRedSlider;
    public Slider HPWhiteSlider;
    

    public Actor AssignedCharacter;
    private RectTransform rt;
    private PlayerCanvas playerCanvas;
    void Start()
    {
        
    }
    public void Initialize(Actor c, PlayerCanvas playerC)
    {
        AssignedCharacter = c;
        playerCanvas = playerC;
        rt = GetComponent<RectTransform>();

        c.OnHealthChanged += (a, b, c) => UpdateSmallHPSlider();
        c.OnHealthChanged += (a, b, c) => { UpdateBigHPSlider(); healthText.text = AssignedCharacter.HP.ToString(); };
        c.OnPoiseChanged += (a) => { UpdateBigPoiseSlider(); poiseText.text = AssignedCharacter.Poise.ToString(); }; 
        c.OnSTMChanged += (a) => UpdateBigSTMSlider();
        c.OnActionCountChanged += (before, after) => {actionCountText.text = after.ToString();};
        
        UpdateBigHPSlider();
        UpdateSmallHPSlider();
        UpdateBigPoiseSlider();
        UpdateBigSTMSlider();
        ToggleTo(false);
        nametext.text = c.Name;
        actionCountText.text = c.ActionCount.ToString();
        healthText.text = AssignedCharacter.HP.ToString();
        poiseText.text = AssignedCharacter.Poise.ToString(); 
    }
    // Update is called once per frame
    private float closeTime;
    void Update()
    {
        if (Time.time > closeTime)
        {
            
        }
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
        if (playerCanvas.isActiveAndEnabled)
        {
            Vector2 canvasPoint = playerCanvas.WorldToCanvasSpace(AssignedCharacter.ObjectTransform.position + worldOffset);
            gameObject.SetActive(true);
            rt.anchoredPosition = canvasPoint;
        }
        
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

    public void Close()
    {
        BigBarContainer.SetActive(false);
        SmallBarContainer.SetActive(false);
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

