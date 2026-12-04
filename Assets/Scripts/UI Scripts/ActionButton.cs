using System;
using TMPro;
using UnityEngine;

public class ActionButton : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private SelectableButton button;
    [SerializeField] private int ActionID;
    [SerializeField] private TextMeshProUGUI ActionNameText;
    [SerializeField] private TextMeshProUGUI ACSTMText;

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Initialize(PlayerController pc, Hero hero)
    {
        button.OnSelectEvent.AddListener(() => pc.OnAbilityPressed(ActionID));
        ActionNameText.text = hero.GetBasicAction(ActionID).ActionName;
        string acstm = $"<sprite name=\"actionenergy\"> {hero.GetBasicAction(ActionID).Cost.ActionCount}";

        if (hero.GetBasicAction(ActionID).Cost.Stamina > 0)
        {
            acstm += $"\n  <sprite name=\"stamina\">{hero.GetBasicAction(ActionID).Cost.Stamina}";
        }
        ACSTMText.text = acstm;
        
        hero.OnTurnPrompt += () => button.SetInteractable(true);
        hero.OnDeclareTurn += (a) => button.SetInteractable(false);
        button.SetInteractable(false);
    }
}
