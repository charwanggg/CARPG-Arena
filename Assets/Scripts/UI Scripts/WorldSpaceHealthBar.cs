using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class WorldSpaceHealthBar : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public GameObject container;
    public Slider HPRedSlider;
    public Slider HPWhiteSlider;
    public Slider poiseSlider;

    public ICharacter AssignedCharacter;
    private GameObject currCamera;
    private float lastSetActive;
    void Start()
    {
        
    }

    public void Initialize(ICharacter c)
    {
        AssignedCharacter = c;
        c.OnHealthChanged += (a, b, c) => UpdateHPSlider();
        // DuelManager.Instance.OnResolvable += (r) =>
        // {
        //     SetHealthBarActive(false);
        // };
        // DuelManager.Instance.OnResolutionEnded += (a) =>
        // {
        //     Debug.Log("RESOLUTION END CALLED");
        //     SetHealthBarActive(false);
        // };
        SetHealthBarActive(false);
    }
    // Update is called once per frame
    void Update()
    {
        if (Time.time > lastSetActive + 2f) SetHealthBarActive(false);
        if (currCamera == null || !currCamera.activeSelf)
        {
            currCamera = GameObject.FindGameObjectWithTag("PlayerCamera");
            if (currCamera == null)
            {
                return;
            }            
        } 
        this.transform.position = AssignedCharacter.ObjectTransform.position + Vector3.up * 2.8f;
        this.transform.forward = currCamera.transform.GetChild(0).forward;
    }

    private Coroutine whiteBarCoroutine;
    public void UpdateHPSlider()
    {
        SetHealthBarActive(true);
        lastSetActive = Time.time;
        if (whiteBarCoroutine != null)
        {
            StopCoroutine(whiteBarCoroutine);
        }
        whiteBarCoroutine = StartCoroutine(LerpWhiteSlider(AssignedCharacter));
        StartCoroutine(LerpPrimarySlider());
    }

    public void SetHealthBarActive(bool b)
    {
        container.SetActive(b);
    }


    private IEnumerator LerpPrimarySlider()
    {
        float a = HPRedSlider.value;
        float b = (float)AssignedCharacter.HP / (float)AssignedCharacter.MaxHealth;
        float elapsed = 0f;
        float duration = 0.15f;
        HPRedSlider.value = a;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            HPRedSlider.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        HPRedSlider.value = b; // Ensure it ends exactly at b 
        //UpdatePoiseSlider(playerID);
    }
    private IEnumerator LerpWhiteSlider(ICharacter p)
    {
        float whiteDelay = 0.5f;
        while (whiteDelay > 0)
        {
            whiteDelay -= Time.deltaTime;
            yield return null;
        }

        float a = HPWhiteSlider.value;
        float b = (float)p.HP / (float)p.MaxHealth;
        HPWhiteSlider.value = a;
        //yield return new WaitForSeconds(0.6f);
        while (HPWhiteSlider.value > b)
        {
            HPWhiteSlider.value -= 0.4f * Time.deltaTime;
            yield return null;
        }

        HPWhiteSlider.value = b;
        whiteBarCoroutine = null;
    }

}
