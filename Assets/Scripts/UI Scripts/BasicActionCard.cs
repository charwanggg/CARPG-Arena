using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BasicActionCard : MonoBehaviour
{
     [SerializeField] private TextMeshProUGUI BasicAttack;
    [SerializeField] private TextMeshProUGUI ActionCount;
    [SerializeField] private TextMeshProUGUI damage;
    [SerializeField] private Button button;
    private PlayerController playerController;
    private IAction action;
    public void InitializeCard(PlayerController pc, int actionID)
    {
        
    }
}
