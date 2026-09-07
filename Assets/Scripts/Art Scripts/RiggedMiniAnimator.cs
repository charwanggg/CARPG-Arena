using UnityEngine;

public class RiggedMiniAnimator : MonoBehaviour
{
    public Animator RigAnimator;

    private void OnValidate()
    {
        if (!RigAnimator)
            RigAnimator = GetComponentInChildren<Animator>();
    }

    public void SetIdle(AnimationClip clip)
    {
        SetIdle(RigAnimator, clip);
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

        overrideController[idleSourceClip] = clip;
        rigAnimator.runtimeAnimatorController = overrideController;
        rigAnimator.Rebind();
        rigAnimator.Update(0f);
    }
}
