using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class UINameCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Slider HPRedSlider;
    public Slider HPWhiteSlider;
    public Slider STMSlider;
    public Slider PotentialSTMSlider;
    public Slider poiseSlider;
    public ActionCountContainer ActionCountContainer;
    public TextMeshProUGUI HPText;
    public TextMeshProUGUI STMText;
    public TextMeshProUGUI PoiseText;
    [SerializeField] private FocusTracking blockFocus;
    [SerializeField] private FocusTracking dodgeFocus;
    [SerializeField] private FocusTracking parryFocus;
    private Hero AssignedCharacter;
    private Coroutine whiteBarCoroutine;
    private float whiteDelay = Mathf.Infinity;
    private PlayerController pc;
    public void Initialize(PlayerController p, Hero h)
    {
        AssignedCharacter = h;
        pc = p;

        AssignedCharacter.OnHealthChanged += (a, b, c) => UpdateHPSlider();
        AssignedCharacter.OnSTMChanged += (a) => UpdateSTMSlider();
        AssignedCharacter.OnPoiseChanged += (a) => UpdatePoiseSlider();
        AssignedCharacter.ghost.OnSTMChanged += (a) => { UpdatePotentialSTMSlider(); };

        ActionCountContainer.InitializeActionCountContainer(AssignedCharacter);

        STMText.text = AssignedCharacter.STM + "/" + AssignedCharacter.MaxSTM; 
        HPText.text = AssignedCharacter.HP + "/" + AssignedCharacter.MaxHP;
        PoiseText.text = AssignedCharacter.Poise.ToString();
        AssignedCharacter.OnPoiseChanged += (a) => {PoiseText.text = AssignedCharacter.Poise.ToString();};
        AssignedCharacter.OnSTMChanged += (a) => {STMText.text = AssignedCharacter.STM + "/" + AssignedCharacter.MaxSTM; };
        AssignedCharacter.OnHealthChanged += (a, b, c) => {HPText.text = AssignedCharacter.HP + "/" + AssignedCharacter.MaxHP; };

        blockFocus.Initialize(AssignedCharacter);
        dodgeFocus.Initialize(AssignedCharacter);
        parryFocus.Initialize(AssignedCharacter);
        
        ResetSliders();
    }
    public void ResetSliders()
    {
        HPRedSlider.value = AssignedCharacter.HP / (float) AssignedCharacter.MaxHP;
        HPWhiteSlider.value = HPRedSlider.value;
        STMSlider.value = AssignedCharacter.STM / (float) AssignedCharacter.MaxSTM;
        poiseSlider.value = AssignedCharacter.Poise / (float) AssignedCharacter.MaxPoise;
        PotentialSTMSlider.value = STMSlider.value;
    }

    public void UpdateSTMSlider()
    {
        pc.StartCoroutine(LerpSTMSlider(0.4f));
    }
    private Coroutine pSTMco;
    public void UpdatePotentialSTMSlider()
    {
        if (pSTMco != null) StopCoroutine(pSTMco);
        pSTMco = pc.StartCoroutine(LerpPotentialSTMSlider(0.25f));
    }
    private IEnumerator LerpPotentialSTMSlider(float duration)
    {
        yield return new WaitForSeconds(0.2f);
        float a = PotentialSTMSlider.value;
        float b = ((float)AssignedCharacter.ghost.STM) / ((float)AssignedCharacter.MaxSTM);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            PotentialSTMSlider.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        PotentialSTMSlider.value = b;
        pSTMco = null;
    }
    public void UpdatePoiseSlider()
    {
        pc.StartCoroutine(LerpPoiseSlider(0.1f));
    }
    
    public void UpdateHPSlider()
    {
        whiteDelay = 0.5f;
        if (whiteBarCoroutine != null)
        {
            StopCoroutine(whiteBarCoroutine);
        }
        whiteBarCoroutine = pc.StartCoroutine(LerpWhiteSlider());
        pc.StartCoroutine(LerpPrimarySlider(0.15f));
    }

    private IEnumerator LerpPoiseSlider(float duration)
    {
        float a = poiseSlider.value;
        float b = (float)AssignedCharacter.Poise / (float)AssignedCharacter.MaxPoise;
        while (poiseSlider.value > b)
        {
            b = (float)AssignedCharacter.Poise / (float)AssignedCharacter.MaxPoise;
            poiseSlider.value -= 1f * Time.deltaTime;
            yield return null;
        }
        poiseSlider.value = b;
    }

    private IEnumerator LerpSTMSlider(float duration)
    {
        float a = STMSlider.value;
        float b = (float)AssignedCharacter.STM / (float)AssignedCharacter.MaxSTM;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            STMSlider.value = Mathf.Lerp(a, b, elapsed / duration);
            PotentialSTMSlider.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        STMSlider.value = b;
    }
    
    private IEnumerator LerpPrimarySlider(float duration)
    {
        float a = HPRedSlider.value;
        float b = (float)AssignedCharacter.HP / (float)AssignedCharacter.MaxHP;
        float elapsed = 0f;
        HPRedSlider.value = a;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            HPRedSlider.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        HPRedSlider.value = b; // Ensure it ends exactly at b
    }
    private IEnumerator LerpWhiteSlider()
    {
        while (whiteDelay > 0)
        {
            whiteDelay-= Time.deltaTime;
            yield return null;
        }

        float a = HPWhiteSlider.value;
        float b = (float)AssignedCharacter.HP / (float)AssignedCharacter.MaxHP;
        HPWhiteSlider.value = a;
        //yield return new WaitForSeconds(0.6f);
        while (HPWhiteSlider.value > b)
        {
            HPWhiteSlider.value -= 0.4f * Time.deltaTime;
            yield return null;
        }

        HPWhiteSlider.value = b;
        whiteDelay = Mathf.Infinity;
        whiteBarCoroutine = null;
    }
}
