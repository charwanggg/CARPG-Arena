using UnityEngine;
using System;
using System.Collections.Generic;
using Unity.VisualScripting;

public class Round
{
    private IActor[] initialOrder;
    private int l;
    private List<IActor> nextRoundOrder;
    public TurnEvent CurrentTurn;
    private LinkedList<TurnEvent> turnOrder;
    // public IReadOnlyList<TurnEvent> TurnOrder => turnOrder as IReadOnlyList<TurnEvent>;
    public Round(IActor[] io)
    {
        initialOrder = io;
        l = initialOrder.Length;
        turnOrder = new LinkedList<TurnEvent>();
        nextRoundOrder = new List<IActor>();
        foreach (IActor c in io)
        {
            turnOrder.AddLast(new CharacterTurn(c));
        }
    }

    public TurnEvent Pop()
    {
        if (turnOrder.Count > 0)
        {
            TurnEvent h = turnOrder.First.Value;
            CurrentTurn = h;
            turnOrder.RemoveFirst();
            return h;
        }
        return null;
    }

    public void Requeue()
    {
        if (CurrentTurn != null)
        {
            turnOrder.AddLast(CurrentTurn);
            CurrentTurn = null;
        }
    }

    public bool isOver()
    {
        return turnOrder.Count == 0;
    }

    public void Push(IActor player)
    {
        turnOrder.AddFirst(new CharacterTurn(player));
    }

    public void Queue(IActor player)
    {
        turnOrder.AddLast(new CharacterTurn(player));
    }

    public TurnEvent Peek()
    {
        return turnOrder.First.Value;
    }

    public void Exhaust(IActor player)
    {
        if (CurrentTurn != null && CurrentTurn is CharacterTurn ct && ct.character == player)
        {
            CurrentTurn = null;
            Debug.Log(player.Name + " has ended their Round");
            nextRoundOrder.Add(player);
            return;
        }
        LinkedListNode<TurnEvent> current = turnOrder.First;
        if (!nextRoundOrder.Contains(player))
        {
            //Remove Actor from turn order
            while (current != null)
            {
                if (current.Value is CharacterTurn && ((CharacterTurn)current.Value).character == player)
                {
                    turnOrder.Remove(current);
                    Debug.Log(player.Name + " has ended their Round");
                    nextRoundOrder.Add(player);
                    return;
                }
                current = current.Next;
            }

            //Else if they are already removed, just add them.
            Debug.Log(player.Name + " has ended their Round");
            nextRoundOrder.Add(player);
        }
    }

    public void RemoveCharacterTurnFromRound(IActor player)
    {

        if (CurrentTurn != null && CurrentTurn is CharacterTurn ct && ct.character == player)
        {
            CurrentTurn = null;
            Debug.Log(player.Name + " has been removed from play");
            return;
        }   
    
        LinkedListNode<TurnEvent> current = turnOrder.First;
        while (current != null)
        {
            if (current.Value is CharacterTurn && ((CharacterTurn)current.Value).character == player)
            {
                turnOrder.Remove(current);
                Debug.Log(player.Name + " has been removed from play");
                return;
            }
            current = current.Next;
        }

        for (int i = 0; i < nextRoundOrder.Count; i++)
        {
            if (nextRoundOrder[i] == player)
            {
                nextRoundOrder.RemoveAt(i);
                Debug.Log(player.Name + " has been removed from play while queued for next round");
                return;
            }
        }
    }

    public IActor[] NextRoundInitalOrder()
    {
        return nextRoundOrder.ToArray();
    }
    public void Rally(IActor player)
    {
        LinkedListNode<TurnEvent> current = turnOrder.First;
        while (current != null)
        {
            if (current.Value is CharacterTurn && ((CharacterTurn)current.Value).character == player)
            {
                turnOrder.Remove(current);
                turnOrder.AddFirst(current);
                return;
            }
            current = current.Next;
        }
    }

    public void Stall(IActor player)
    {
        LinkedListNode<TurnEvent> current = turnOrder.First;
        while (current != null)
        {
            if (current.Value is CharacterTurn && ((CharacterTurn)current.Value).character == player)
            {
                turnOrder.Remove(current);
                turnOrder.AddLast(current);
                return;
            }
            current = current.Next;
        }
    }
    public void Advance(IActor player, int positions)
    {
        if (turnOrder == null || positions <= 0) return;

        LinkedListNode<TurnEvent> node = turnOrder.First;

        while (node != null)
        {
            if (node.Value is CharacterTurn && ((CharacterTurn)node.Value).character == player)
            {
                LinkedListNode<TurnEvent> current = node;

                // Move 'positions' steps up (toward the head)
                for (int i = 0; i < positions && current.Previous != null; i++)
                {
                    current = current.Previous;
                }

                if (current != node)
                {
                    turnOrder.Remove(node);
                    turnOrder.AddBefore(current, node);
                }
                return; // Only move the first matching node
            }
            node = node.Next;
        }
    }

    public void Delay(IActor player, int positions)
    {
        if (turnOrder == null || positions <= 0) return;

        LinkedListNode<TurnEvent> node = turnOrder.First;

        while (node != null)
        {
            if (node.Value is CharacterTurn && ((CharacterTurn)node.Value).character == player)
            {
                LinkedListNode<TurnEvent> current = node;

                for (int i = 0; i < positions && current.Next != null; i++)
                {
                    current = current.Next;
                }

                if (current != node)
                {
                    turnOrder.Remove(node);
                    turnOrder.AddAfter(current, node);
                }
                return; // Only move the first matching node
            }
            node = node.Next;
        }
    }
    public List<TurnEvent> asList()
    {
        return new List<TurnEvent>(turnOrder);
    }

    public IActor[] GetCharacters()
    {
        return initialOrder;
    }
}

public abstract class TurnEvent
{
    public abstract void Execute();
}

public class CharacterTurn : TurnEvent
{
    public IActor character { get; private set; }
    public CharacterTurn(IActor c)
    {
        character = c;
    }

    public override void Execute()
    {
        character.PromptTurn();
    }
}
