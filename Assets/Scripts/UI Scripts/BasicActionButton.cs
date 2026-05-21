using UnityEngine;

public class BasicActionButton : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private UnderlineSelectButton button;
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
