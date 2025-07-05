using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public interface IActionBit
{
    float dur { get; }
    VisualEffect GetVFX();
    void Resolve(out string info);
}
