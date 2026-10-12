using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class BasicActionsCanvas : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public SelectableButtonGroup buttonGroup;
    [SerializeField] private UnderlineButton dodgeButton;
    private bool initialized = false;
    private PlayerController pc;
    void Start()
    {
    }

    public void Initialize(PlayerController p)
    {
        initialized = true;
        pc = p;
        InitializeDodgeButton();
        StartCoroutine(SelectAfterFrame());
        pc.AssignedCharacter.OnTurnPrompt += OnEnable;
    }

    private IEnumerator SelectAfterFrame()
    {
        yield return null; // Wait for the end of the frame
        buttonGroup.Select(0);
    } 
    // Update is called once per frame
    void Update()
    {
        
    }

    public void InitializeDodgeButton()
    {
        pc.AssignedCharacter.OnReactionPrompt += (a) => dodgeButton.SetInteractable(true);
        pc.AssignedCharacter.OnDeclareReaction += (a) => dodgeButton.SetInteractable(false);
        dodgeButton.OnClickEvent.AddListener(() =>
        {
            var dodge = new DodgeReaction(pc.AssignedCharacter) { NetworkID = 1 };
            pc.OnReactionPressed(dodge);
        });
        dodgeButton.SetInteractable(false);
    }

    void OnEnable()
    {
        if (initialized)
        {
            buttonGroup.Select(0);
        }
    }
}
