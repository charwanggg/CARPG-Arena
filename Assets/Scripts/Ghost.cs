using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public enum ActionFailure
{
    None,
    WeaponNotEquipped,
    InsufficientHands,
    InsufficientResources,
    TurnEnded,
    NotActing
}

public class Ghost : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] GhostObject ghostObj;

    //Current State [i] should represent the Husk's State after this action ends. 
    public GhostState CurrentState;
    public Vector2Int BoardPosition => CurrentState.BoardPosition;
    public int GetAmmo(IWeapon weapon) => CurrentState.Ammo.GetRemaining(weapon);

    public bool TryGetAmmo(IWeapon weapon, out int rounds)
    {
        rounds = 0;
        return CurrentState.Ammo != null && CurrentState.Ammo.TryGetRemaining(weapon, out rounds);
    }

    public bool IsPlanning => ghostActive;

    public void Reload(IWeapon weapon)
    {
        CurrentState.Ammo.Reload(weapon);
        NotifyAmmo(weapon);
    }

    private void NotifyAmmo(IWeapon weapon)
    {
        OnWeaponAmmoChanged?.Invoke(weapon);
    }

    private void RefreshAmmoTrackers()
    {
        if (OnWeaponAmmoChanged == null || CurrentState.Hands == null) return;
        foreach (IWeapon weapon in CurrentState.Hands.Keys)
            NotifyAmmo(weapon);
    }

    public int ActionCount
    {
        get => CurrentState.ActionCount;
        private set
        {
            OnActionCountChanged?.Invoke(CurrentState.ActionCount, value);
            CurrentState.ActionCount = value;
        }
    }
    public int STM { 
        get => CurrentState.STM;
        private set
        {
            int newVal = Mathf.Clamp(value, 0, 1000);
            CurrentState.STM = newVal;
            OnSTMChanged?.Invoke(newVal - CurrentState.STM);
        }
    }

    public List<Buff> Buffs => CurrentState.Buffs; 
    private Stack<GhostState> stateStack;
    public event System.Action<int> OnSTMChanged;
    public event System.Action<int, int> OnActionCountChanged;
    public event System.Action OnWeaponsInHandChanged;
    public event System.Action<IWeapon> OnWeaponAmmoChanged;
    private Actor character;
    private bool ghostActive;
    void Start()
    {
    }

    // Update is called once per frame
    void Update()
    {
    }

    public void SetGhostActive(bool b)
    {
        ghostActive = b;
        UpdateGhostObjectVisibility();
        RefreshAmmoTrackers();
    }

    public void UpdateGhost(Actor c)
    {
        stateStack = new Stack<GhostState>();
        GhostState iniState = new GhostState()
        {
            Actor = c,
            STM = c.STM,
            ActionCount = c.ActionCount,
            BoardPosition = c.BoardPosition,
            Buffs = c.Buffs.ToList<Buff>(),
            Hands = new Dictionary<IWeapon, int>(c.Hands),
            Ammo = new WeaponAmmo(c.Inventory ?? System.Array.Empty<IWeapon>()),
            BlockFocus = c.BlockFocus,
            ParryFocus = c.ParryFocus,
            DodgeFocus = c.DodgeFocus,
        };
        character = c;
        

        CurrentState = iniState;
        RefreshAmmoTrackers();
        transform.position = BattleField.Instance.BoardToWorldSpace(BoardPosition);
        UpdateGhostObjectVisibility();
    }

    public List<GhostState> GetGhostStates()
    {
        List<GhostState> ret = stateStack.ToList();
        ret.Reverse();
        ret.Add(CurrentState);
        return ret;
    }

    // Snapshots are chronological: initial state, then one state per action.
    public void RestorePlanningStates(IReadOnlyList<GhostState> states)
    {
        if (states == null || states.Count == 0)
            throw new System.ArgumentException("At least one planning state is required", nameof(states));

        stateStack = new Stack<GhostState>();
        for (int i = 0; i < states.Count - 1; i++)
            stateStack.Push(Copy(states[i]));
        CurrentState = Copy(states[states.Count - 1]);
        character = CurrentState.Actor;
        RefreshAmmoTrackers();
        transform.position = BattleField.Instance.BoardToWorldSpace(BoardPosition);
        UpdateGhostObjectVisibility();
    }

    public bool TryPerformAction(SimpleAction hovered, out ActionFailure failure)
    {
        failure = ActionFailure.None;
        if (hovered is WeaponAction weaponAction &&
            (!CurrentState.Hands.TryGetValue(weaponAction.Weapon, out int hands) || hands < weaponAction.Weapon.RequiredHands))
        {
            failure = hands == 0 ? ActionFailure.WeaponNotEquipped : ActionFailure.InsufficientHands;
            
            if (character is Hero h)
            {
                if (hands == 0)
                {
                    h.HandleOnMessage("Weapon not equipped");
                }
                else
                {
                    h.HandleOnMessage($"Weapon requires {weaponAction.Weapon.RequiredHands} hands to use");
                }
            }
            return false;
        }
        

        GhostState statePostAction = Copy(CurrentState);

        List<ActionAffectingBuff> needsTrigger = new List<ActionAffectingBuff>();
        
        for (int i = Buffs.Count - 1; i >= 0; i--)
        {
            Buff b = Buffs[i];
            if (b is ActionAffectingBuff acrb)
            {
                if (acrb.AffectsAction(hovered))
                {
                    int reduction = (int)b.getModifierOfType(BuffType.ActionCountReduction);
                    hovered.ModifyActionCount(reduction);
                    needsTrigger.Add(acrb);
                }
            }
        }   

        //Debug.Log
        if (CanConsume(hovered)) {
            stateStack.Push(CurrentState);
            CurrentState = statePostAction; 

            foreach (ActionAffectingBuff acrb in needsTrigger)
            {
                acrb.OnTrigger();
            }
            
            Consume(hovered);
            if (hovered is InstantResolution ir)
            {
                ir.InstantResolve();
            }
            if (hovered is Movement m)
            {
                MoveTo(m.Destination);
            }           
            
            return true;
        }
        else
        {
            failure = ActionFailure.InsufficientResources;
            if (character is Hero h)
            {
                bool noAC = false;
                bool noSTM = false;
                if (hovered.Cost.ActionCount > CurrentState.ActionCount)
                {
                    noAC = true;
                }
                if (hovered.Cost.Stamina > CurrentState.STM)
                {
                    noSTM = true;
                }

                if (noAC && noSTM)
                {
                    h.HandleOnMessage("Insufficient Action Energy<sprite name=\"actionenergy\"> and Stamina.");
                }
                else if (noAC)
                {
                    h.HandleOnMessage("Insufficient Action Energy<sprite name=\"actionenergy\"> ");
                }
                else if (noSTM)
                {
                    h.HandleOnMessage("Insufficient Stamina");
                }
                else if (!CurrentState.Ammo.CanSpend((hovered as WeaponAction)?.Weapon, hovered.Cost.Ammo))
                {
                    h.HandleOnMessage("Insufficient Ammo");
                }
            }
            
        }
        return false;
    }

    private void Consume(SimpleAction action)
    {
        ResourceCost resourceCost = action.Cost;
        IWeapon weapon = (action as WeaponAction)?.Weapon;
        CurrentState.Ammo.Spend(weapon, resourceCost.Ammo);
        if (resourceCost.Ammo > 0 && weapon.WeaponInfo.magazineSize > 0)
            NotifyAmmo(weapon);
        ActionCount -= resourceCost.ActionCount;
        STM -= resourceCost.Stamina;
        CurrentState.BlockFocus -= resourceCost.BlockFocus;
        CurrentState.DodgeFocus -= resourceCost.DodgeFocus;
        CurrentState.ParryFocus -= resourceCost.ParryFocus;
    }

    public bool CanConsume(SimpleAction action)
    {
        ResourceCost resourceCost = action.Cost;
        return CurrentState.ActionCount >= resourceCost.ActionCount
            && CurrentState.STM >= resourceCost.Stamina
            && CurrentState.BlockFocus >= resourceCost.BlockFocus
            && CurrentState.DodgeFocus >= resourceCost.DodgeFocus
            && CurrentState.ParryFocus >= resourceCost.ParryFocus
            && CurrentState.Ammo.CanSpend((action as WeaponAction)?.Weapon, resourceCost.Ammo);
    }

    public Reaction TryPerformReaction(Reaction r, IHitBit currReacting, List<IHitBit> bits, List<SimpleAction> actions)
    {
        if (!ReactionPlanning.TryGetOption(r, currReacting, bits, actions,
                ReactionResources.FromGhost(this), Buffs, out ReactionOption option))
        {
            return null;
        }

        GhostState statePostAction = Copy(CurrentState);
        stateStack.Push(CurrentState);
        CurrentState = statePostAction;

        foreach (ReactionActionCountAffectingBuff buff in option.BuffsToTrigger)
        {
            buff.OnTrigger();
        }

        STM -= option.Cost.Stamina;
        ActionCount -= option.Cost.ActionCount;
        CurrentState.BlockFocus -= option.Cost.BlockFocus;
        CurrentState.DodgeFocus -= option.Cost.DodgeFocus;
        CurrentState.ParryFocus -= option.Cost.ParryFocus;

        r.ApplyReactionToHits(currReacting, actions, bits);
        return r;
    }

    public void ReceiveBuff(Buff b)
    {
        Debug.Log("BUFF GHOST " + b.Name);
        if (b.IsUnique)
        {
            System.Type buffType = b.GetType();
            Buffs.RemoveAll(existing => existing.GetType() == buffType);
        }

        Buffs.Add(b);
        b.OnApplyGhost(this);
    }

    public void RearrangeBag(Dictionary<IWeapon, int> weaponHandDictionary)
    {
        if (weaponHandDictionary == null ||
            (character is Hero hero && !hero.IsLegalBagRearrangement(weaponHandDictionary)))
        {
            return;
        }

        Dictionary<IWeapon, int> previousHands = CurrentState.Hands;
        CurrentState.Hands = new Dictionary<IWeapon, int>(weaponHandDictionary);

        HashSet<IWeapon> weapons = new HashSet<IWeapon>(weaponHandDictionary.Keys);
        if (previousHands != null)
        {
            weapons.UnionWith(previousHands.Keys);
        }

        foreach (IWeapon weapon in weapons)
        {
            if (weapon == null) continue;

            int previousCount = previousHands != null && previousHands.TryGetValue(weapon, out int oldCount)
                ? oldCount
                : 0;
            int currentCount = weaponHandDictionary.TryGetValue(weapon, out int newCount)
                ? newCount
                : 0;

            if (previousCount < 1 && currentCount > 0)
            {
                weapon.GhostEquip(this);
            }
            else if (previousCount > 0 && currentCount < 1)
            {
                weapon.GhostUnequip(this);
            }
        }

        OnWeaponsInHandChanged?.Invoke();
    }
    public void RemoveBuff(Buff b)
    {
        Buffs.Remove(b);
    }
    public void RestoreToLast()
    {
        // Debug.Log("stack count: " + stateStack.Count());
        // Debug.Log("Current AC: " + CurrentState.ActionCount);
        // Debug.Log("CurrentState Hash: " + CurrentState.GetHashCode());  
        // GhostState prev = stateStack.Pop();
        // Debug.Log("Prev Hash: " + prev.GetHashCode());  
        // Debug.Log("Prev AC: " + prev.ActionCount);
        // Debug.Log("Peek Hash: " + stateStack.Peek().GetHashCode());
        // Debug.Log("post pop stack count: " + stateStack.Count());
        // Debug.Log("This should also be Current AC: " + prev.ActionCount);
        // CurrentState = stateStack.Peek();
        // Debug.Log("AC before|after: " + prev.ActionCount + " | " +  CurrentState.ActionCount);
        // // STM = CurrentState.STM;
        // // ActionCount = CurrentState.ActionCount;
        // MoveTo(CurrentState.BoardPosition);

        //Debug.Log("Current State " + CurrentState.BoardPosition + " | AC: "  + CurrentState.ActionCount + " | STM: " + CurrentState.STM);
        GhostState prev = stateStack.Pop();
        CurrentState = prev;
        RefreshAmmoTrackers();
        //Debug.Log("AC before|after: " + prev.ActionCount + " | " +  CurrentState.ActionCount);
        STM = CurrentState.STM;
        ActionCount = CurrentState.ActionCount;
        OnWeaponsInHandChanged?.Invoke();
        // Debug.Log(CurrentState.BoardPosition + " " + character.BoardPosition);
        // Debug.Log("Current State " + CurrentState.BoardPosition + " | AC: "  + CurrentState.ActionCount + " | STM: " + CurrentState.STM);
        MoveTo(CurrentState.BoardPosition);
    }

    public void Move(Vector2Int v)
    {
        CurrentState.BoardPosition += v;
        transform.position = BattleField.Instance.BoardToWorldSpace(BoardPosition);
        UpdateGhostObjectVisibility();
    }
    public void MoveTo(Vector2Int v)
    {
        CurrentState.BoardPosition = v;
        transform.position = BattleField.Instance.BoardToWorldSpace(BoardPosition);
        UpdateGhostObjectVisibility();
    }

    private void UpdateGhostObjectVisibility()
    {
        if (ghostObj == null)
        {
            return;
        }

        bool heroGhostHasMoved = character is Hero &&
                                 CurrentState.BoardPosition != character.BoardPosition;
        bool shouldShow = ghostActive &&
                          (character is not Hero || heroGhostHasMoved);
        ghostObj.gameObject.SetActive(shouldShow);
        if (character != null && shouldShow) ghostObj.SetActor(character);
        
    }

    public static GhostState Copy(GhostState original)
    {
        GhostState copy = new GhostState()
        {
            Actor = original.Actor,
            STM = original.STM,
            ActionCount = original.ActionCount,
            BoardPosition = original.BoardPosition,
            Buffs = original.Buffs.ToList<Buff>(),
            Hands = new Dictionary<IWeapon, int>(original.Hands),
            Ammo = new WeaponAmmo(original.Ammo),
            BlockFocus = original.BlockFocus,
            DodgeFocus = original.DodgeFocus,
            ParryFocus = original.ParryFocus,
        };
        return copy;
    }
}

public struct GhostState
{
    public WeaponAmmo Ammo;
    public Actor Actor;
    public int ActionCount;
    public int STM;
    public Vector2Int BoardPosition;
    public List<Buff> Buffs; 
    public Dictionary<IWeapon, int> Hands;
    public int BlockFocus;
    public int ParryFocus;
    public int DodgeFocus;
    
}

