using System;
using UnityEngine;

// Identifies a character resource by name.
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

public class ResourceField
{
    private int _value;
    public int Value => _value;
    public int Min { get; set; }
    public int Max { get; set; }

    public event Action<int, int> OnChanged; // (prev, curr)

    public ResourceField(int initial, int min = 0, int max = int.MaxValue)
    {
        Min = min;
        Max = max;
        _value = Mathf.Clamp(initial, min, max);
    }

    public void Delta(int amount) => Set(_value + amount);

    public void Set(int newValue)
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
        Set(newMax);
    }
}
