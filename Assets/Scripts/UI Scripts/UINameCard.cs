using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UINameCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Image Icon;
    public Slider HPRedSlider;
    public Slider HPWhiteSlider;
    public Slider STMSlider;
    public Slider PotentialSTMSlider;
    public Slider poiseSlider;
    public TextMeshProUGUI nameText;
    public ActionCountContainer ActionCountContainer;
    public TextMeshProUGUI HPText;
    public TextMeshProUGUI STMText;
    
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
    public void ResetSliders(Hero h)
    {
        if (h != null)
        {
            HPRedSlider.value = 1f;
            HPWhiteSlider.value = 1f;
            STMSlider.value = 1f;
            poiseSlider.value = 1f;
            PotentialSTMSlider.value = 1f;

            // ActionCountContainer.UpdateActionCount(h.ActionCount);
            // ActionCountContainer.UpdateHoveredActionCount(0, 13);
        }

    }
}
