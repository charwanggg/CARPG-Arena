using System.Collections;
using UnityEngine;

public class ActionReactionWaitDisplay : MonoBehaviour
{
    [SerializeField] private SlidingCanvas wait;
    [SerializeField] private SlidingCanvas action;
    [SerializeField] private SlidingCanvas reaction;

    private const int Hidden = -1;
    private const int Waiting = 0;
    private const int Acting = 1;
    private const int Reacting = 2;

    private PlayerController pc;
    private int displayedState = int.MinValue;

    public void Initialize(PlayerController pc)
    {
        this.pc = pc;
        CloseAll();
        RefreshDisplay();
    }

    private void OnEnable()
    {
        displayedState = int.MinValue;
        if (pc != null)
        {
            RefreshDisplay();
        }
    }

    private void Update()
    {
        if (pc != null)
        {
            RefreshDisplay();
        }
    }

    private void RefreshDisplay()
    {
        int desiredState = GetDesiredState();
        if (desiredState == displayedState)
        {
            return;
        }

        displayedState = desiredState;
        ToggleTo(desiredState);
    }

    private int GetDesiredState()
    {
        Hero character = pc?.AssignedCharacter;
        if (character == null || character.IsDead ||
            character.DecisionState == DecisionState.Dead ||
            character.DecisionState == DecisionState.Resolving ||
            DuelManager.Instance.CurrentState == DuelManager.State.Resolve)
        {
            return Hidden;
        }

        switch (character.DecisionState)
        {
            case DecisionState.Acting:
                return Acting;
            case DecisionState.Reacting:
                return Reacting;
            case DecisionState.Waiting:
                return Waiting;
            default:
                return Hidden;
        }
    }

    private int openRequestVersion;

    private void ToggleTo(int state)
    {
        CloseAll();
        int requestVersion = openRequestVersion;

        if (state == Waiting)
        {
            StartCoroutine(WaitUntilOpen(wait, state, requestVersion, 0.5f));
        }
        else if (state == Acting)
        {
            StartCoroutine(WaitUntilOpen(action, state, requestVersion, 0.5f));
        }
        else if (state == Reacting)
        {
            StartCoroutine(WaitUntilOpen(reaction, state, requestVersion, 0.5f));
        }
    }

    private IEnumerator WaitUntilOpen(SlidingCanvas canvas, int state, int requestVersion, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (requestVersion != openRequestVersion || state != displayedState)
        {
            yield break;
        }

        canvas.Open();
    }

    private void CloseAll()
    {
        openRequestVersion++;
        wait.Close();
        action.Close();
        reaction.Close();
    }
}
