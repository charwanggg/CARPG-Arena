using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OnTeamHuskDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Image pfp;
    [SerializeField] private Button button;

    public void Initialize(HuskTeamBuilder teamBuilder, HuskBuild build)
    {
        Refresh(build);
        button.onClick.AddListener(() => teamBuilder.TryRemoveFromTeam(build));
    }

    internal void SetInteractable(bool interactable) => button.interactable = interactable;

    internal void Refresh(HuskBuild build)
    {
        nameText.text = build.displayName;
        pfp.sprite = GeneralInfoManager.Instance.DefaultHuskActorData.GetIcon(build.iconID);
    }
}
