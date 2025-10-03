using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;

public class DuelManager : MonoBehaviour
{
    private static DuelManager instance;
    public static DuelManager Instance
    {
        get
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                return null;
            }
            if (instance == null)
            {
                Instantiate(Resources.Load<DuelManager>("DuelManager"));
            }
#endif
            return instance;
        }
    }
    private Queue<IEnumerator> events;
    private void Awake()
    {
        events = new Queue<IEnumerator>();
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    [SerializeField] private Hero[] players;
    public LayerMask Units;
    public LayerMask Ground;
    private ICharacter active;
    private Round round;
    private int currID;
    private Dictionary<ICharacter, List<IActionBit>> heroesToReact;
    public event System.Action<List<IAction>> OnPlayerDeclareTurn;
    public event System.Action<List<IAction>> OnPlayerDeclareReaction;
    public event System.Action OnRoundEnd;
    public event System.Action OnBeginResolve;
    public enum State
    {
        Turn,
        Reaction,
        Resolve,
        Event,
    }
    private State currState;
    private List<IAction> declaredActions;
    private List<IActionBit> declaredBits;
    public int RoundNumber { get; private set; }
    void Start()
    {
        int currID = 0;
        foreach (Hero p in players)
        {
            p.AssignDuelID(currID);
            p.ResetActionCount();
            currID++;
        }
        ICharacter[] initialOrder = new ICharacter[] { players[0], players[1] };
        round = new Round(initialOrder);
        
        BattleField.Instance.InitializeBattleField();
        players[0].Spawn(new Vector2Int(1, BattleField.Instance.length / 2 - 2));
        players[1].Spawn(new Vector2Int(1, BattleField.Instance.length / 2 + 1));

        NextTurn();
        RoundNumber = 1;
    }

    void Update()
    {
        // if (currState == State.Turn)
        // {

        // }
        // else if (currState == State.Reaction)
        // {

        // }
        // else if (currState == State.Resolve)
        // {

        // }

        // if (Input.GetKeyDown(KeyCode.O))
        // {
        //     TurnEvent t = round.Pop();
        //     if (t is CharacterTurn)
        //     {
        //         active = ((CharacterTurn)t).character;
        //     }
        //     t.Execute();
        // }
    }

    public void LockInTurn(List<IAction> actions, int declaredCharID) //replace with encrypted Token?
    {
        if (declaredCharID == active.DuelID && currState == State.Turn)
        {
            Debug.Log(active.Name + " declared their turn!");
            declaredActions = actions;
            declaredBits = new List<IActionBit>();
            heroesToReact = new Dictionary<ICharacter, List<IActionBit>>();
            foreach (IAction a in declaredActions)
            {
                declaredBits.AddRange(a.bits);
                foreach (IActionBit bit in a.bits)
                {
                    if (bit is HitBit)
                    {
                        HitBit hbit = (HitBit)bit;
                        List<IActionBit> toReact;
                        if (heroesToReact.TryGetValue(hbit.Target, out toReact))
                        {
                            toReact.Add(bit);
                        }
                        else
                        {
                            heroesToReact.Add(hbit.Target, new List<IActionBit> { bit });
                        }
                    }
                }
            }
            foreach (KeyValuePair<ICharacter, List<IActionBit>> kv in heroesToReact)
            {
                if (kv.Key is Hero && kv.Key.canReact)
                {
                    Debug.Log(kv.Key + " is reacting");
                    ((Hero)kv.Key).PromptReaction(kv.Value, declaredActions);
                    currState = State.Reaction;
                }
            }
            if (heroesToReact.Count == 0)
            {
                currState = State.Resolve;
                StartCoroutine(ResolveActions(declaredActions));
            }
            //((Hero)((HitBit)declaredBits.ElementAt(0)).target).PromptReaction(declaredBits);
        }
    }

    public void NextTurn()
    {
        if (round.isOver())
        {
            Debug.Log("Round " + RoundNumber + " is over");
            NewRound();
            return;
        }

        TurnEvent t = round.Pop();
        if (t is CharacterTurn)
        {
            active = ((CharacterTurn)t).character;
        }
        else { active = null; }
        t.Execute();

        currState = State.Turn;
    }

    private IEnumerator WaitForNextTurn()
    {
        while (currState == State.Event)
        {
            yield return null;
        }
        NextTurn();
    }

    private void NewRound()
    {
        RoundNumber++;
        Debug.Log("Round " + RoundNumber + " begins");
        round = new Round(round.NextRoundInitalOrder());
        foreach (ICharacter c in round.GetCharacters())
        {
            c.StartRound(RoundNumber);
        }
        NextTurn();
    }

    public void PlayerEndsRound(ICharacter c)
    {
        round.EndRound(c);
    }

    // public void PlayerContinuesActing(ICharacter c)
    // {
    //     round.Queue(c);
    // }

    public void LockInReaction(ICharacter c)
    {
        Debug.Log("Reactions locked in for " + c.Name);
        heroesToReact.Remove(c);
        Debug.Log("No longer waiting for response from " + c.Name + ". \n Still Waiting for " + heroesToReact.Count + " other characters");
        if (heroesToReact.Count == 0)
        {
            currState = State.Resolve;
            StartCoroutine(ResolveActions(declaredActions));
        }

        foreach (KeyValuePair<ICharacter, List<IActionBit>> react in heroesToReact)
        {
            Debug.Log(react.Key.Name);
        }
    }
    private int currIndex;
    IEnumerator ResolveActions(List<IAction> actions)
    {
        OnBeginResolve?.Invoke();
        currIndex = 0;
        for (int i = 0; i < actions.Count; i++)
        {
            currIndex = i;
            yield return StartCoroutine(actions.ElementAt(i).ResolveCoroutine);
        }
        active.EndTurn();
        NextTurn();
    }

    public void InsertActionFront(IAction a)
    {
        if (currState == State.Resolve)
        {
            declaredActions.Insert(currIndex + 1, a);
        }
        else
        {
            Debug.Log("CANNOT INSERT NOW");
        }
    }
    public void InsertActionEnd(IAction a)
    {
        if (currState == State.Resolve)
        {
            declaredActions.Add(a);
        }
        else
        {
            Debug.Log("CANNOT INSERT NOW");
        }
    }

    public bool canAct()
    {
        return false;
    }

    public Hero[] PlayerArray()
    {
        return players;
    }
    
    public void QueueTurnEvent(IEnumerator coroutine)
    {
        events.Enqueue(coroutine);
        StartCoroutine(RunEvents());
        Debug.Log("Started Running Coroutine");
    }

    private IEnumerator RunEvents()
    {
        // State oldstate = currState;
        // currState = State.Event;
        Debug.Log(events.Count + "COUNT ");
        while (events.Count > 0)
        {
            Debug.Log("Started Dequeuing");
            yield return StartCoroutine(events.Dequeue());
        }
        yield return null;
    }
} 