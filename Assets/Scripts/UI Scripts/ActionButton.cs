using UnityEngine;

public class ActionButton : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private SelectableButton button;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Initialize(PlayerController pc)
    {
        pc.AssignedCharacter.OnTurnPrompt += () => button.SetInteractable(true);
        pc.AssignedCharacter.OnDeclareTurn += (a) => button.SetInteractable(false);
        button.SetInteractable(false);
    }
}
