using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RestingStatDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI HuskDisplayName;
    [SerializeField] private TextMeshProUGUI HuskLevel;

    [SerializeField] private TextMeshProUGUI HuskBlockFocus;
    [SerializeField] private TextMeshProUGUI HuskDodgeFocus;
    [SerializeField] private TextMeshProUGUI HuskParryFocus;
    [SerializeField] private TextMeshProUGUI HuskStats1;
    [SerializeField] private TextMeshProUGUI HuskStats2;

    [Header("Sliders")]
    [SerializeField] private TextMeshProUGUI HPText;
    [SerializeField] private TextMeshProUGUI StaminaText;
    [SerializeField] private TextMeshProUGUI PoiseText;
    [SerializeField] private Slider HPRedSlider;
    [SerializeField] private Slider HPWhiteSlider;
    [SerializeField] private Slider StaminaSlider;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        UpdateStatDisplay(SinglePlayerCampaignManager.Instance.CurrSelectedHusk);
        SinglePlayerCampaignManager.Instance.OnHuskChange += UpdateStatDisplay;
        SinglePlayerCampaignManager.Instance.OnHuskStatChange += UpdateStatDisplay;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void UpdateStatDisplay(CampaignHusk husk)
    {
        ActorStats stats = husk.stats;
        HuskDisplayName.text = husk.displayName;
        HuskLevel.text = "Level " + stats.Level.ToString();

        HuskBlockFocus.text = Hero.GetStartingBlockFocus(stats.DFS).ToString();
        HuskDodgeFocus.text = Hero.GetStartingDodgeFocus(stats.SPD).ToString();
        HuskParryFocus.text = Hero.GetStartingParryFocus(stats.RES).ToString();
        HuskStats1.text = $"{stats.VIT} \n {stats.STR} \n {stats.DEX} \n {stats.MAG}";
        HuskStats2.text = $"{stats.END} \n {stats.DFS} \n {stats.SPD} \n {stats.RES}";

        int maxHP = Hero.GetStartingHP(stats.VIT);
        int maxStamina = Hero.GetStartingSTM(stats.END);
        int maxPoise = Hero.GetStartingPoise(stats.RES);

        HPText.text = $"{maxHP}";
        StaminaText.text = $"{maxStamina}";
        PoiseText.text = $"{maxPoise}";
    
        HPRedSlider.value = 1f;
        HPWhiteSlider.value = 1f;
        StaminaSlider.value = 1f;
    }

    public void UpdateStatDisplay(HuskBuild husk)
    {
        ActorStats stats = husk.stats;
        HuskDisplayName.text = husk.displayName;
        HuskLevel.text = "Level " + stats.Level.ToString();

        HuskBlockFocus.text = Hero.GetStartingBlockFocus(stats.DFS).ToString();
        HuskDodgeFocus.text = Hero.GetStartingDodgeFocus(stats.SPD).ToString();
        HuskParryFocus.text = Hero.GetStartingParryFocus(stats.RES).ToString();
        HuskStats1.text = $"{stats.VIT} \n {stats.STR} \n {stats.DEX} \n {stats.MAG}";
        HuskStats2.text = $"{stats.END} \n {stats.DFS} \n {stats.SPD} \n {stats.RES}";

        int maxHP = Hero.GetStartingHP(stats.VIT);
        int maxStamina = Hero.GetStartingSTM(stats.END);
        int maxPoise = Hero.GetStartingPoise(stats.RES);

        HPText.text = $"{maxHP}";
        StaminaText.text = $"{maxStamina}";
        PoiseText.text = $"{maxPoise}";
    
        HPRedSlider.value = 1f;
        HPWhiteSlider.value = 1f;
        StaminaSlider.value = 1f;
    }
}
