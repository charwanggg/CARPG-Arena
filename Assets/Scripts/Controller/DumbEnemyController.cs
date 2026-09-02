using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class DumbEnemyController : MonoBehaviour, Controller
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
        Actor closestEnemy = AssignedCharacter.ClosestEnemy();

        while (AssignedCharacter.DeclaredActions.Count < 2)
        {
            if (BattleField.Distance(closestEnemy.BoardPosition, AssignedCharacter.ghost.BoardPosition) > 1)
            {
                MoveAction move = AssignedCharacter.GetBasicAction(0) as MoveAction;
                List<Vector2Int> path = BattleField.Instance.FindPath(AssignedCharacter.ghost.BoardPosition, closestEnemy.BoardPosition, true);

                for (int i = 0; i < path.Count; i++)
                {
                    move.PathTo(path[i]);
                }

                AddAction(move);
                
            }
            else
            {
                int i = Random.Range(0, 2);
                SimpleAction sa = AssignedCharacter.Hands.Keys.ToList()[0].GetAction(i);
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
