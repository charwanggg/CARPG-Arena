using UnityEngine;

public class EndTurnButton : MonoBehaviour
{
    [SerializeField] private GameObject EndTurn;
    [SerializeField] private GameObject Wait;
    [SerializeField] private GameObject CommitReaction;
    
    public void Initialize(PlayerController pc)
    {
        pc.AssignedCharacter.OnTurnPrompt += () => ToggleTo(0);
        pc.AssignedCharacter.OnReactionPrompt += (a) => ToggleTo(2);
        pc.AssignedCharacter.OnDeclareReaction += (a) => ToggleTo(1);
        pc.AssignedCharacter.OnDeclareTurn += (a) => ToggleTo(1);
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void ToggleTo(int i)
    {
        EndTurn.SetActive(i == 0);
        Wait.SetActive(i == 1);
        CommitReaction.SetActive(i == 2);
    }
}
