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
        RefreshTeamIndex();
        button.onClick.AddListener(OnClick);
    }

    internal void SetInteractable(bool interactable) => button.interactable = interactable;

    internal void RefreshTeamIndex() => SetTeamIndex(teamBuilder.GetTeamIndex(build));

    private void OnClick()
    {
        if (teamIndex >= 0)
        {
            teamBuilder.TryRemoveFromTeam(build);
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
