using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class WorldSpaceHealthBar : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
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
    private CanvasGroup bigcg;
    void Start()
    {
        
    }

    public void Initialize(IActor c)
    {
        AssignedCharacter = c;
        bigcg = BigBarContainer.GetComponent<CanvasGroup>();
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
        if (currCamera == null || !currCamera.activeSelf)
        {
            currCamera = GameObject.FindGameObjectWithTag("PlayerCamera");
            if (currCamera == null)
            {
                return;
            }            
        } 
        this.transform.position = AssignedCharacter.ObjectTransform.position + Vector3.up * 2.4f;
        this.transform.forward = currCamera.transform.GetChild(0).forward;
    }

    public void ToggleTo(bool toggleToBig)
    {

        // if (scaleCoroutine != null)
        // {
        //     StopCoroutine(scaleCoroutine);
        // }
        // scaleCoroutine = StartCoroutine(ScaleCoroutine(toggleToBig));
        BigBarContainer.SetActive(toggleToBig);
        SmallBarContainer.SetActive(!toggleToBig);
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
        float b = (float)AssignedCharacter.HP / (float)AssignedCharacter.MaxHealth;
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
        float b = (float)AssignedCharacter.HP / (float)AssignedCharacter.MaxHealth;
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
    private IEnumerator ScaleCoroutine(bool toggleToBig)
    {
        if (toggleToBig) {
            BigBarContainer.SetActive(true);
            SmallBarContainer.SetActive(false);
        } else
        {
            yield return new WaitForSeconds(0.1f);
        }

        Vector3 start = BigBarContainer.transform.localScale;
        Vector3 target = toggleToBig? new Vector3(1f, 1f, 1f) : new Vector3 (0.5f, 0.5f, 0.5f);

        float startAlpha = bigcg.alpha;
        float endAlpha = toggleToBig? 1 : 0;

        float t = 0;
        float elapsed = 0f;
        float duration = toggleToBig ? 0.25f : 0.5f;
        
        while (t < duration)
        {
            t = curve.Evaluate(elapsed / duration);

            BigBarContainer.transform.localScale = Vector3.Lerp(start, target, t);
            bigcg.alpha = Mathf.Lerp(startAlpha, endAlpha, t);

            elapsed += Time.deltaTime;
            yield return null;
        }
        BigBarContainer.transform.localScale = target;
        bigcg.alpha = endAlpha;

        if (!toggleToBig)
        {
            BigBarContainer.SetActive(false);
            SmallBarContainer.SetActive(true);
        } 
    }

}
