using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SelectableHuskBuild : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Image pfp;
    [SerializeField] private GameObject onTeamImage;
    [SerializeField] private TextMeshProUGUI teamNumber;
    [SerializeField] private Button button;

    private HuskTeamBuilder teamBuilder;
    private HuskBuild build;
    private int teamIndex = -1;

    public void Initialize(HuskTeamBuilder teamBuilder, HuskBuild build)
    {
        this.teamBuilder = teamBuilder;
        this.build = build;
        nameText.text = build.displayName;
        pfp.sprite = GeneralInfoManager.Instance.DefaultHuskActorData.GetIcon(build.iconID);
        SetTeamIndex(teamBuilder.GetTeamIndex(build));
        button.onClick.AddListener(OnClick);
    }

    internal void SetInteractable(bool interactable) => button.interactable = interactable;

    private void OnClick()
    {
        if (teamIndex >= 0)
        {
            if (teamBuilder.TryRemoveFromTeam(build))
                SetTeamIndex(-1);
        }
        else if (teamBuilder.TryAddToTeam(build, out int openIndex))
        {
            SetTeamIndex(openIndex);
        }
    }

    private void SetTeamIndex(int index)
    {
        teamIndex = index;
        bool isOnTeam = index >= 0;
        teamNumber.text = isOnTeam ? (index + 1).ToString() : string.Empty;
        onTeamImage.SetActive(isOnTeam);
    }
}
