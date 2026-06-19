// Pure helpers for the Focus economy. Centralizes the deft-cost rule and the
// "check + charge" sequence that every reaction class was duplicating.
//
// Cost rule (CLAUDE.md): a deft hit costs 2 Focus, a normal hit costs 1.
// Pool selection rule: each FocusType maps to one Hero pool.
//
// Usage:
//   if (!FocusEconomy.TryChargeForHit(Reactor, ReactionType, currHB)) return false;
//
// Replaces the per-class:
//   int focusCost = (currHB != null && currHB.IsDeft) ? 2 : 1;
//   if (Reactor != null && Reactor.XxxFocus >= focusCost) {
//       ...
//       Reactor.ConsumeFocus(ReactionType, focusCost);
//       return true;
//   }
//   return false;
public static class FocusEconomy
{
    public const int NormalCost = 1;
    public const int DeftCost = 2;

    public static int CostOf(IHitBit hit)
    {
        return CostOf(hit != null && hit.IsDeft);
    }

    public static int CostOf(bool isDeft)
    {
        return isDeft ? DeftCost : NormalCost;
    }

    public static int Available(IFocusReactor reactor, FocusType type)
    {
        if (reactor == null) return 0;
        switch (type)
        {
            case FocusType.Block: return reactor.BlockFocus;
            case FocusType.Dodge: return reactor.DodgeFocus;
            case FocusType.Parry: return reactor.ParryFocus;
            default: return 0;
        }
    }

    public static bool CanAfford(IFocusReactor reactor, FocusType type, int cost)
    {
        return Available(reactor, type) >= cost;
    }

    // Try to charge `cost` Focus from `reactor`'s `type` pool. Returns true on
    // success. On failure returns false and leaves the pool unchanged.
    public static bool TryCharge(IFocusReactor reactor, FocusType type, int cost)
    {
        if (!CanAfford(reactor, type, cost)) return false;
        reactor.ConsumeFocus(type, cost);
        return true;
    }

    // Convenience: deduct the appropriate cost for `hit` from `reactor`'s pool.
    public static bool TryChargeForHit(IFocusReactor reactor, FocusType type, IHitBit hit)
    {
        return TryCharge(reactor, type, CostOf(hit));
    }
}
