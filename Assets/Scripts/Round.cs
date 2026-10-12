using UnityEngine;
using System;
using System.Collections.Generic;
using Unity.VisualScripting;

public class Round
{
    private Actor[] initialOrder;
    private List<Actor> nextRoundOrder;
    public TurnEvent CurrentTurn;
    private LinkedList<TurnEvent> turnOrder;
    // public IReadOnlyList<TurnEvent> TurnOrder => turnOrder as IReadOnlyList<TurnEvent>;
    public Round(Actor[] io)
    {
        initialOrder = io;
        turnOrder = new LinkedList<TurnEvent>();
        nextRoundOrder = new List<Actor>();
        foreach (Actor c in io)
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

    public void Push(Actor player)
    {
        turnOrder.AddFirst(new CharacterTurn(player));
    }

    public void Queue(Actor player)
    {
        turnOrder.AddLast(new CharacterTurn(player));
    }

    public TurnEvent Peek()
    {
        return turnOrder.First.Value;
    }

    public void Exhaust(Actor player)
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

    public void RemoveCharacterTurnFromRound(Actor player)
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

    public Actor[] NextRoundInitalOrder()
    {
        return nextRoundOrder.ToArray();
    }
    public void Rally(Actor player)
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

    public void Stall(Actor player)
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
    public void Advance(Actor player, int positions)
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

    public void Delay(Actor player, int positions)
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

    public Actor[] QueuedActors()
    {
        var actors = new List<Actor>();
        foreach (TurnEvent turn in turnOrder)
            if (turn is CharacterTurn characterTurn) actors.Add(characterTurn.character);
        return actors.ToArray();
    }

    public Actor[] NextRoundActors() => nextRoundOrder.ToArray();

    public void ApplyNetworkState(Actor current, Actor[] queued, Actor[] nextRound)
    {
        CurrentTurn = current == null ? null : new CharacterTurn(current);
        turnOrder.Clear();
        if (queued != null)
            foreach (Actor actor in queued) turnOrder.AddLast(new CharacterTurn(actor));
        nextRoundOrder = nextRound == null ? new List<Actor>() : new List<Actor>(nextRound);
    }

    public Actor[] GetCharacters()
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
    public Actor character { get; private set; }
    public CharacterTurn(Actor c)
    {
        character = c;
    }

    public override void Execute()
    {
        if (character.IsDead) return;
        character.PromptTurn();
    }
}

