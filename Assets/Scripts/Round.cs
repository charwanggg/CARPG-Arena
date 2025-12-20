using UnityEngine;
using System;
using System.Collections.Generic;
using Unity.VisualScripting;

public class Round
{
    private readonly int _StackMaxSize = 16;
    private ICharacter[] initialOrder;
    private int l;
    private List<ICharacter> nextRoundOrder;
    public TurnEvent CurrentTurn;
    private LinkedList<TurnEvent> turnOrder;
    // public IReadOnlyList<TurnEvent> TurnOrder => turnOrder as IReadOnlyList<TurnEvent>;
    public Round(ICharacter[] io)
    {
        initialOrder = io;
        l = initialOrder.Length;
        turnOrder = new LinkedList<TurnEvent>();
        nextRoundOrder = new List<ICharacter>();
        foreach (ICharacter c in io)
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

    public void Push(ICharacter player)
    {
        turnOrder.AddFirst(new CharacterTurn(player));
    }

    public void Queue(ICharacter player)
    {
        turnOrder.AddLast(new CharacterTurn(player));
    }

    public TurnEvent Peek()
    {
        return turnOrder.First.Value;
    }

    public void EndRound(ICharacter player)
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
            Debug.Log(player.Name + " has ended their Round");
            nextRoundOrder.Add(player);
        }
    }

    public ICharacter[] NextRoundInitalOrder()
    {
        return nextRoundOrder.ToArray();
    }
    public void Rally(ICharacter player)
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

    public void Stall(ICharacter player)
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
    public void Advance(ICharacter player, int positions)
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

    public void Delay(ICharacter player, int positions)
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

    public ICharacter[] GetCharacters()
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
    public ICharacter character { get; private set; }
    public CharacterTurn(ICharacter c)
    {
        character = c;
    }

    public override void Execute()
    {
        character.PromptTurn();
    }
}
