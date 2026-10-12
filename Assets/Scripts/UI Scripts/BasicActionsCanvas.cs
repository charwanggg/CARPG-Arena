using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class BasicActionsCanvas : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public SelectableButtonGroup buttonGroup;
    [SerializeField] private ClassicButton dodgeButton;
    private bool initialized = false;
    private PlayerController pc;
    void Start()
    {
    }

    public void Initialize(PlayerController p, Hero hero)
    {
        initialized = true;
        pc = p;
        InitializeDodgeButton(hero);
        StartCoroutine(SelectAfterFrame());
        hero.OnTurnPrompt += OnEnable;

        foreach(SelectableButton b in buttonGroup.buttons)
        {
            b.GetComponent<ActionButton>().Initialize(pc, hero);
        }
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

    public void InitializeDodgeButton(Hero hero)
    {
        hero.OnReactionPrompt += (a) => dodgeButton.SetInteractable(true);
        hero.OnCommitsReaction += (a) => dodgeButton.SetInteractable(false);
        dodgeButton.OnClickEvent.AddListener(() => pc.OnReactionPressed(new DodgeReaction(hero) { NetworkID = 1 }));
        dodgeButton.SetInteractable(false);
    }

    void OnEnable()
    {
        if (initialized && gameObject.activeSelf)
        {
            StartCoroutine(WaitBeforeSelectingFirstButton(0.1f));
        }
    }

    void OnDisable()
    {
        if (initialized)
        {
            buttonGroup.Select(null);
        }
    }

    public IEnumerator WaitBeforeSelectingFirstButton(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        buttonGroup.Select(0);
    }
}
