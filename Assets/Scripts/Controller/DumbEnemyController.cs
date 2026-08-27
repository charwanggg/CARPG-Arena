using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class DumbeEnemyController : MonoBehaviour, Controller
{
    public Actor AssignedCharacter;
    
    public void InitializeController()
    {
        AssignedCharacter.OnTurnPrompt += BeginThinkingTurn;
        AssignedCharacter.OnReactionPrompt += (_) => BeginThinkingReaction();
    }

    public void BeginThinkingTurn()
    {
        StartCoroutine(ThinkingTurnCoroutine());
    }

    private IEnumerator ThinkingTurnCoroutine()
    {
        Debug.Log("THINKING TURN");
        yield return new WaitForSeconds(1.5f);
        List<SimpleAction> possible = AssignedCharacter.GetAvailableActions().ToList();
        MoveAction move = possible[0] as MoveAction;

        Actor closestEnemy = AssignedCharacter.ClosestEnemy();

        while (AssignedCharacter.DeclaredActions.Count < 2)
        {

            if (BattleField.Distance(closestEnemy.BoardPosition, AssignedCharacter.ghost.BoardPosition) > 1)
            {
                List<Vector2Int> path = BattleField.Instance.FindPath(AssignedCharacter.BoardPosition, closestEnemy.BoardPosition);

                for (int i = 0; i < path.Count; i++)
                {
                    move.PathTo(path[i]);
                }

                AddAction(move);
            }

            else
            {
                SimpleAction sa = AssignedCharacter.Hands.Keys.ToList()[0].GetAction(0);
                (sa as SingleTarget).TargetTargetable(closestEnemy);
                AddAction(sa);

                if (AssignedCharacter.ghost.ActionCount < sa.Cost.ActionCount)
                {
                    break;
                }
            }
        }        
        if (AssignedCharacter.DeclaredActions.Count < 1)
        {
            SaveAction save = AssignedCharacter.GetBasicAction(5) as SaveAction;
            AddAction(save);
        }
        AssignedCharacter.SendTurnToDM();
    }

    public void BeginThinkingReaction()
    {
        StartCoroutine(ThinkingReactionsCoroutine());
    }

    private IEnumerator ThinkingReactionsCoroutine()
    {
        Debug.Log("THINKING REACTION");
        yield return new WaitForSeconds(0.5f);
        AssignedCharacter.EndReactionDeclaration();
        DuelManager.Instance.LockInReaction(AssignedCharacter);
    }

    public void AddAction(SimpleAction simpleAction)
    {
        AssignedCharacter.DeclareAction(simpleAction);
    }
    public void EndTurn() {

    }

    public void AddReaction(Reaction reaction)
    {
        
    }
    public void SetCurrReactingTo(IHitBit hb)
    {
        
    }
    public void CommitReactions()
    {
        
    }
}
