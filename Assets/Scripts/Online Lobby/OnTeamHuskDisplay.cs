using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class OnTeamHuskDisplay : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private Image pfp;

    public void Initialize(HuskBuild build)
    {
        nameText.text = build.displayName;
        pfp.sprite = GeneralInfoManager.Instance.DefaultHuskActorData.GetIcon(build.iconID);
    }
}
