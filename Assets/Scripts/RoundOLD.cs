using UnityEngine;
using System;
using System.Collections.Generic;

public class RoundOLD {
    private readonly int _StackMaxSize = 16;
    private ICharacter[] initialOrder;
    private TurnNode head;
    private TurnNode tail;
    private int size;
    private int endedOn;
    private int l;
    private List<ICharacter> nextRoundOrder;
    public RoundOLD(ICharacter[] io)
    {
        initialOrder = io;
        l = initialOrder.Length;
        head = null;
        tail = null;
        size = 0;
        foreach (ICharacter c in io)
        {
            Queue(c);
        }
        nextRoundOrder = new List<ICharacter>();
    }

    public ICharacter Pop() {
        if (size > 0) {
            size--;
            TurnNode h = head;
            head = h.next;
            if (h.player is Hero && ((Hero) h.player).actionCount > 0)
            {
                Queue(h.player);
            }
            return h.player;
        }
        return null;
    }

    public void Push(ICharacter player)
    {
        if (size == 0)
        {
            TurnNode first = new TurnNode(player);
            head = first;
            tail = first;
            size++;
            return;
        }
        TurnNode oldHead = head;
        head = new TurnNode(player, oldHead);
        size++;
    }

    public void EndRound(ICharacter player)
    {
        ICharacter currChar = head.player;
        TurnNode prevNode = null;
        TurnNode currNode = head;
        while (currNode != null)
        {
            currChar = currNode.player;
            if (currChar == player)
            {
                if (prevNode != null)
                {
                    prevNode.next = currNode.next;
                }
                else
                {
                    head = currNode.next;
                }
                nextRoundOrder.Add(player);
                break;
            }
            prevNode = currNode;
            currNode = currNode.next;
        }
    }

    public void Advance(ICharacter player)
    {

    }

    public ICharacter Peek()
    {
        return head.player;
    }

    public void Queue(ICharacter player)
    {
        if (size == 0)
        {
            Debug.Log("First Queued");
            TurnNode first = new TurnNode(player);
            head = first;
            tail = first;
            size++;
            return;
        }
        TurnNode oldTail = tail;
        tail = new TurnNode(player);
        oldTail.next = tail;
        size++;
    }

    public List<ICharacter> asList() {
        List<ICharacter> ret = new List<ICharacter>();
        TurnNode curr = head;
        while (curr != null) {
            ret.Add(curr.player);
            curr = curr.next;
        }
        return ret;
    }

    internal class TurnNode
    {
        internal TurnNode next;
        public ICharacter player { get; private set; }
        public TurnNode(ICharacter p)
        {
            player = p;
            next = null;
        }
        public TurnNode(ICharacter p, TurnNode n)
        {
            player = p;
            next = n;
        }
        public TurnNode GetNext() => next;
        public TurnNode copy()
        {
            return new TurnNode(player);
        }
    }
}