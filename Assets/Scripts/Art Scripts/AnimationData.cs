using UnityEngine;

[CreateAssetMenu(fileName = "New AnimationData", menuName = "AnimationData", order = 500)]
public class AnimationData : ScriptableObject
{
    public AnimationClip Left;
    public AnimationClip Right;
}
