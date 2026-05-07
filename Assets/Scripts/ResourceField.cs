using System;
using UnityEngine;

// Identifies which resource a delta is mutating. Used by network state-delta
// replication and any other code that needs to address resources by name.
public enum StatKind
{
    HP,
    STM,
    Poise,
    ActionCount,
    BlockFocus,
    DodgeFocus,
    ParryFocus,
}

// Unified mutate-with-event pattern for character resources (HP, STM, Poise,
// ActionCount, Focus pools). One module owns:
//   - the current value, clamped to [Min, Max]
//   - OnChanged(prev, curr) firing on each successful mutation
//   - an optional authority gate that blocks Set/Delta on non-authoritative
//     instances (e.g. Hero mirrors on the guest)
//
// Two write paths:
//   - Set/Delta — gameplay code path; respects IsAuthoritative.
//   - ApplyAuthoritativeDelta — bypasses the gate, used by network delta
//     receivers to write incoming state without re-running gameplay logic.
public class ResourceField
{
    private int _value;
    public int Value => _value;
    public int Min { get; set; }
    public int Max { get; set; }

    // Optional gate. null = always authoritative (offline or host).
    // Set by NetworkSession on guest to a false-returning predicate so local
    // mutations no-op and network deltas are the only thing that changes state.
    public Func<bool> IsAuthoritative;

    public event Action<int, int> OnChanged; // (prev, curr)

    public ResourceField(int initial, int min = 0, int max = int.MaxValue)
    {
        Min = min;
        Max = max;
        _value = Mathf.Clamp(initial, min, max);
    }

    public void Set(int newValue)
    {
        if (IsAuthoritative != null && !IsAuthoritative()) return;
        ApplyAuthoritativeDelta(newValue);
    }

    public void Delta(int amount) => Set(_value + amount);

    public void ApplyAuthoritativeDelta(int newValue)
    {
        int clamped = Mathf.Clamp(newValue, Min, Max);
        if (clamped == _value) return;
        int prev = _value;
        _value = clamped;
        OnChanged?.Invoke(prev, clamped);
    }

    public void SetMaxAndRefill(int newMax)
    {
        Max = newMax;
        ApplyAuthoritativeDelta(newMax);
    }
}
