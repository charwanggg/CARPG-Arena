using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class ActionReactionWaitDisplay : MonoBehaviour
{
    
    [SerializeField] private SlidingCanvas wait;
    [SerializeField] private SlidingCanvas action;
    [SerializeField] private SlidingCanvas reaction;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Initialize(PlayerController pc)
    {
        
        pc.AssignedCharacter.OnTurnPrompt += () => ToggleTo(1);
        pc.AssignedCharacter.OnDeclareTurn += (_) => {Debug.Log("WALLHAA"); ToggleTo(0);};
        DuelManager.Instance.OnBeginResolve += () => {Debug.Log("BRO WHT"); CloseAll();};
        pc.AssignedCharacter.OnReactionPrompt += (_) => ToggleTo(2);

        CloseAll();
    }

    private IEnumerator WaitUntiBeforeToggle(int i, float delay)
    {
        yield return new WaitForSeconds(delay);
        ToggleTo(i);
    }

    private IEnumerator WaitUntiBeforeOpen(SlidingCanvas sc, float delay)
    {
        yield return new WaitForSeconds(delay);
        sc.Open();
    }

    void CloseAll()
    {
        StopAllCoroutines();
        wait.Close();
        action.Close();
        reaction.Close();
    }

    void ToggleTo(int i)
    {
        if (i == 0)
        {
            StartCoroutine(WaitUntiBeforeOpen(wait, 0.5f));
            action.Close();
            reaction.Close();
        }
        else if (i == 1)
        {
            StartCoroutine(WaitUntiBeforeOpen(action, 0.5f));
            wait.Close();
            reaction.Close();
        }
        else if (i == 2)
        {
            StartCoroutine(WaitUntiBeforeOpen(reaction, 0.5f));
            wait.Close();
            action.Close();
        }
    }
    
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
