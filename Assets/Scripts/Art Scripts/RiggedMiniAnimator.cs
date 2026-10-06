using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class RiggedMiniAnimator : MonoBehaviour
{
    public Animator RigAnimator;

    private void OnValidate()
    {
        if (!RigAnimator)
            RigAnimator = GetComponentInChildren<Animator>();
    }

    public void SetMaterial(Material mat)
    {
        List<SkinnedMeshRenderer> skinRenderers = this.GetComponentsInChildren<SkinnedMeshRenderer>().ToList();
        foreach (Renderer r in skinRenderers)
            r.sharedMaterial = mat;
    }

    public void SetIdle(AnimationClip clip)
    {
        SetIdle(RigAnimator, clip);
    }

    public void PlayStanceBreak()
    {
        RigAnimator.SetTrigger("StanceBreak");
    }

    public void PlayRecovery()
    {
        RigAnimator.SetTrigger("Recovery");
    }

    public static void SetIdle(Animator rigAnimator, AnimationClip clip)
    {
        if (!rigAnimator || !clip)
            return;

        RuntimeAnimatorController controller = rigAnimator.runtimeAnimatorController;
        if (!controller)
            return;

        AnimatorClipInfo[] defaultStateClips = rigAnimator.GetCurrentAnimatorClipInfo(0);
        if (defaultStateClips.Length == 0 || !defaultStateClips[0].clip)
            return;

        AnimationClip idleSourceClip = defaultStateClips[0].clip;
        AnimatorOverrideController overrideController =
            controller as AnimatorOverrideController ??
            new AnimatorOverrideController(controller);

        // GetCurrentAnimatorClipInfo returns the replacement clip after the first
        // override. Resolve it back to the controller's source clip so subsequent
        // weapon swaps keep updating the same idle state.
        if (controller is AnimatorOverrideController)
        {
            List<KeyValuePair<AnimationClip, AnimationClip>> overrides =
                new List<KeyValuePair<AnimationClip, AnimationClip>>(overrideController.overridesCount);
            overrideController.GetOverrides(overrides);

            KeyValuePair<AnimationClip, AnimationClip> currentOverride =
                overrides.FirstOrDefault(overridePair => overridePair.Value == idleSourceClip);
            if (currentOverride.Key)
            {
                idleSourceClip = currentOverride.Key;
            }
        }

        overrideController[idleSourceClip] = clip;
        rigAnimator.runtimeAnimatorController = overrideController;
        rigAnimator.Rebind();
        rigAnimator.Update(0f);
    }
}
