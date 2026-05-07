// The reactor surface FocusEconomy actually needs. Hero implements this
// trivially; tests use a fake. Two adapters = a real seam.
public interface IFocusReactor
{
    int BlockFocus { get; }
    int DodgeFocus { get; }
    int ParryFocus { get; }
    void ConsumeFocus(FocusType type, int cost);
}
