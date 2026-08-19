using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;

public class RiggedMiniAnimator : MiniAnimator
{
    public Animator RigAnimator;
    public void SetIdle(AnimationClip clip)
    {
        SetIdle(RigAnimator, clip);
    }
}