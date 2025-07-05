using UnityEngine;
using System;
using System.Collections.Generic;

public class Cycle {
    private readonly int _StackMaxSize = 16;
    private ICharacter[] initialOrder;
    private TurnNode head;
    private TurnNode tail;
    private int size;
    private int endedOn;
    private int l;

    public Cycle(ICharacter[] io)
    {
        initialOrder = io;
        int initSize = _StackMaxSize * 3 / 4;
        l = initialOrder.Length;
        head = null;
        tail = null;
        size = 0;
        for (int i = 0; i < initSize; i++)
        {
            this.Queue(initialOrder[i % l]);
            endedOn = i % l;
        }
    }

    public ICharacter Pop() {
        if (size > 0) {
            size--;
            TurnNode h = head;
            head = h.next;
            if (size < _StackMaxSize / 4) {
                Refill();
            }
            return h.GetPlayer();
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

    public ICharacter Peek()
    {
        return head.GetPlayer();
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

    private void Refill() {
        for (int i = endedOn + 1; i < (_StackMaxSize * 3 / 4) + endedOn; i++)
        {
            this.Queue(initialOrder[i % l]);
            endedOn = i % l;
        }
    }

    public List<ICharacter> asList() {
        List<ICharacter> ret = new List<ICharacter>();
        TurnNode curr = head;
        while (curr != null) {
            ret.Add(curr.GetPlayer());
            curr = curr.next;
        }
        return ret;
    }

    internal class TurnNode
    {
        internal TurnNode next;
        private ICharacter player;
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
        public ICharacter GetPlayer()
        {
            return player;
        }
    }
}