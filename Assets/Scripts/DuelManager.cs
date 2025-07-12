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
    private void Awake()
    {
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
    private Hero active;
    private Round round;
    private int currID;
    private Dictionary<ICharacter, List<IActionBit>> heroesToReact;
    public event System.Action<List<IAction>> OnPlayerDeclareTurn;
    public event System.Action<List<IAction>> OnPlayerDeclareReaction;
    public enum State
    {
        Turn,
        Reaction,
        Resolve,
    }
    private State currState;
    private List<IAction> declaredActions;
    private List<IActionBit> declaredBits;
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
        NextTurn();
        BattleField.Instance.InitializeBattleField();
        players[0].Spawn(new Vector2Int(1, BattleField.Instance.size / 2 - 5));
        players[1].Spawn(new Vector2Int(1, BattleField.Instance.size / 2 + 5));
    }

    void Update()
    {
        if (currState == State.Turn)
        {

        }
        else if (currState == State.Reaction)
        {

        }
        else if (currState == State.Resolve)
        {

        }

        if (Input.GetKeyDown(KeyCode.O))
        {
            active = (Hero)round.Pop();
            active.PromptTurn();
            print("ACTIVE: " + active.name);
        }
        if (Input.GetKeyUp(KeyCode.P))
        {
            round.Push(active);
            print("RALLY: " + round.Peek());
        }
    }

    public void LockInTurn(List<IAction> actions, int declaredCharID) //replace with encrypted Token?
    {
        if (declaredCharID == active.DuelID && currState == State.Turn)
        {
            Debug.Log(active.name + " declared their turn!");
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
                        if (heroesToReact.TryGetValue(hbit.target, out toReact))
                        {
                            toReact.Add(bit);
                        }
                        else
                        {
                            heroesToReact.Add(hbit.target, new List<IActionBit> { bit });
                        }
                    }
                }
            }
            foreach (KeyValuePair<ICharacter, List<IActionBit>> kv in heroesToReact)
            {
                if (kv.Key is Hero && kv.Key.canReact)
                {
                    Debug.Log(kv.Key + " is reacting");
                    ((Hero)kv.Key).PromptReaction(kv.Value);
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
        active = (Hero)round.Pop();
        print("ACTIVE: " + active.name);
        active.PromptTurn();
        currState = State.Turn;
        TurnDeclarationCanvas.Instance.Clear();
    }

    public void LockInReaction(ICharacter c)
    {
        Debug.Log("Reactions locked in for " + c.name);
        heroesToReact.Remove(c);
        Debug.Log("No longer waiting for response from " + c.name);
        if (heroesToReact.Count == 0)
        {
            currState = State.Resolve;
            StartCoroutine(ResolveActions(declaredActions));
        }
        
    }


    IEnumerator ResolveActions(List<IAction> actions)
    {
        foreach (IAction action in actions)
        {
            print(action.description);
            yield return StartCoroutine(ResolveActionBits(action.bits));
        }
        NextTurn();
    }
    IEnumerator ResolveActionBits(List<IActionBit> bits)
    {
        foreach (IActionBit bit in bits)
        {
            string resolutionInfo;
            bit.Resolve(out resolutionInfo);
            Debug.Log(resolutionInfo);
            if (bit.AnimationCoroutine != null) yield return StartCoroutine(bit.AnimationCoroutine);
        }
    }
    void PromptAction()
    {
        //Create a TextInput Object
        //Wait for it to be entered
    }

    public bool canAct()
    {
        return false;
    }

    public Hero[] PlayerArray()
    {
        return players;
    }
    
    
} 