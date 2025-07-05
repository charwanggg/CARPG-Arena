using System;
using System.Collections;
using System.Collections.Generic;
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
    private bool[] canHeroAct;
    private Hero active;
    private Round round;
    private int currID;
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
        active = (Hero)round.Pop();
        print("ACTIVE: " + active.name);
        active.StartTurn();
        currState = State.Turn;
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

        if (Input.GetKeyDown(KeyCode.W))
        {
            active = (Hero)round.Pop();
            active.StartTurn();
            print("ACTIVE: " + active.name);
        }
        if (Input.GetKeyUp(KeyCode.R))
        {
            round.Push(active);
            print("RALLY: " + round.Peek());
        }
        if (Input.GetKeyUp(KeyCode.Return))
        {
            // foreach (IActionBit a in declaredBits)
            // {
            //     if (a.GetType() == typeof(HitBit))
            //     {
            //         ((HitBit) a).SetReaction(new PlayerBlockBit((Hero)((HitBit)a).GetTarget()));
            //         i++;
            //     }
            // }
            //StartCoroutine(ResolveActions(actions));
        }
    }

    public void GiveTurn(List<IAction> actions, int declaredCharID) //replace with encrypted Token?
    {
        if (declaredCharID == active.DuelID && currState == State.Turn)
        {
            Debug.Log(active.name + "declared their turn!");
            declaredActions = actions;
            declaredBits = new List<IActionBit>();
            foreach (IAction a in declaredActions)
            {
                declaredBits.AddRange(a.bits);
            }
            currState = State.Reaction;
        }
    }
    IEnumerator ResolveActions(List<IAction> actions)
    {
        foreach (IAction action in actions)
        {
            print(action.description);
            StartCoroutine(ResolveActionBits(action.bits));
            yield return new WaitForSeconds(0.5f);
        }
    }
    IEnumerator ResolveActionBits(List<IActionBit> bits)
    {
        foreach (IActionBit bit in bits)
        {
            bit.GetVFX().enabled = true;
            bit.GetVFX().Play();
            string resolutionInfo;
            bit.Resolve(out resolutionInfo);
            print(resolutionInfo);
            yield return new WaitForSeconds(bit.dur);
            bit.GetVFX().enabled = false;
        }
        currState = State.Turn;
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

    string GetTurn(Hero p)
    {
        return p.GetCurrInput();
    }

    public Hero[] PlayerArray()
    {
        return players;
    }
} 