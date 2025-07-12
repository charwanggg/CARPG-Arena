using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.VFX;

public interface IActionBit
{
    float dur { get; }
    IEnumerator AnimationCoroutine { get; }
    void Resolve(out string info);
}
