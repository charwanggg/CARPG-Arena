using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.IO;


public class BagAction : SimpleAction, InstantResolution, NoRepeat, IActionCandidateSource
{
    public override IChoiceCodec ChoiceCodec => BagActionCodec.Instance;
    public override ActionPayload? ToPayload()
    {
        if (ActionUser?.DuelID == null || !isInputComplete) return null;
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        ChoiceCodec.Write(this, writer);
        return new ActionPayload
        {
            actorDuelID = ActionUser.DuelID.Value,
            sourceIndex = -1,
            actionIndex = 6,
            data = stream.ToArray()
        };
    }
    public override string ActionName => "Bag";
    public override string Description { get; }
    public override ResourceCost BaseCost => new ResourceCost(ac: 1, stm: 0);
    public override int TargetRange => 0;
    public override bool IsAttack => false;
    public override Actor ActionUser { get; }
    public override GameObject Token => GeneralInfoManager.Instance.GetToken("Bag");

    public BagAction(Actor a)
    {
        ActionUser = a;
    }

    public override List<IActionBit> Bits
    {
        get
        {
            List<IActionBit> ret = new List<IActionBit>();
            return ret;
        }
    }

    public override SimpleAction Copy()
    {
        BagAction copy = new BagAction(ActionUser);
        if (WeaponHandDictionary != null)
        {
            copy.SetFinalBagSetUp(WeaponHandDictionary);
        }

        return copy;
    }

    private Dictionary<IWeapon, int> WeaponHandDictionary;
    private Dictionary<IWeapon, int> previousHands;
    public IReadOnlyDictionary<IWeapon, int> WeaponHands => WeaponHandDictionary;

    public void SetFinalBagSetUp(Dictionary<IWeapon, int> weaponHandDict)
    {
        WeaponHandDictionary = weaponHandDict == null
            ? null
            : new Dictionary<IWeapon, int>(weaponHandDict);
    }

    public IEnumerable<SimpleAction> GenerateCandidates(ActionPlanningContext context)
    {
        Actor actor = context.Actor ?? ActionUser;
        if (actor == null || !ReferenceEquals(actor, ActionUser) || actor.Inventory == null)
        {
            yield break;
        }

        List<IWeapon> weapons = new List<IWeapon>();
        HashSet<IWeapon> seenWeapons = new HashSet<IWeapon>();
        foreach (IWeapon weapon in actor.Inventory)
        {
            if (weapon != null && seenWeapons.Add(weapon))
            {
                weapons.Add(weapon);
            }
        }

        Dictionary<IWeapon, int> handSetup = new Dictionary<IWeapon, int>();
        foreach (SimpleAction candidate in GenerateHandSetups(
                     weapons,
                     handSetup,
                     weaponIndex: 0,
                     handsRemaining: actor.HandSize))
        {
            yield return candidate;
        }
    }

    private IEnumerable<SimpleAction> GenerateHandSetups(
        IReadOnlyList<IWeapon> weapons,
        Dictionary<IWeapon, int> handSetup,
        int weaponIndex,
        int handsRemaining)
    {
        if (weaponIndex >= weapons.Count)
        {
            BagAction candidate = new BagAction(ActionUser);
            candidate.SetFinalBagSetUp(handSetup);
            yield return candidate;
            yield break;
        }

        IWeapon weapon = weapons[weaponIndex];
        int maxHandsForWeapon = Mathf.Min(weapon.MaxHands, handsRemaining);
        for (int handCount = 0; handCount <= maxHandsForWeapon; handCount++)
        {
            handSetup[weapon] = handCount;
            foreach (SimpleAction candidate in GenerateHandSetups(
                         weapons,
                         handSetup,
                         weaponIndex + 1,
                         handsRemaining - handCount))
            {
                yield return candidate;
            }
        }
    }

    public override bool isInputComplete
    {
        get
        {
            if (ActionUser is not Hero hero ||
                !hero.IsLegalBagRearrangement(WeaponHandDictionary))
                return false;
            foreach (var entry in WeaponHandDictionary)
                if (entry.Value > entry.Key.MaxHands) return false;
            return true;
        }
    }

    public override IInputHandler GetInputHandler()
    {
        return new BagInput(this);
    }
    public void InstantResolve()
    {
        if (!isInputComplete) return;
        previousHands = new Dictionary<IWeapon, int>(ActionUser.ghost.CurrentState.Hands);
        ActionUser.ghost.RearrangeBag(WeaponHandDictionary);
    }
    public void Undo()
    {
        if (previousHands == null) return;
        ActionUser.ghost.RearrangeBag(previousHands);
        previousHands = null;
    }
    public override IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.7f);
            (ActionUser as Hero).RearrangeBag(WeaponHandDictionary);
            yield return new WaitForSeconds(0.4f);
        }
    }

}


public class BagInput : IInputHandler
{
    protected BagAction action;
    private IBagService bagService;
    private PlayerController pc;
    private const string SelfIndicatorId = "Self";
    
    public BagInput(BagAction a)
    {
        action = a;
    }

    public virtual void FirstInitialize()
    {
        
        //pc.InputPrompts.Hide();
    }

    public void SetController(PlayerController c)
    {
        pc = c;
        bagService = pc.BagService;
        pc.BagService.SetLocked(false);
    }
    public virtual void OnMouseDown(Vector2 pos)
    {
        
    }

    public virtual void OnMouseUp(Vector2 pos)
    {   
        
    }
    public virtual void OnMouseMove(Vector2 pos)
    {
        
    }

    public virtual void OnAltUp(Vector2 pos)
    {
        action.SetFinalBagSetUp(bagService.GetWeaponHandDictionary());

        pc.AddAction(action);
        pc.HandleFinishAction();
        pc.BagService.SetLocked(true);
    }

    public virtual void OnAltDown(Vector2 pos)
    {
        
    }

    public virtual void InitializeInput()
    {
        pc.Indicators.ShowTarget(SelfIndicatorId, action.ActionUser.BoardPosition);
    }

    public virtual void HideIndicators()
    {
        pc?.Indicators.Hide(SelfIndicatorId);
    }

    public void Enter() {}
    public void Exit() {}
}
