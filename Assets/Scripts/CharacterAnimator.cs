using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

public class CharacterAnimator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] Animation animation;
    [SerializeField] AnimationClip idle;

    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private int activeInput = 0;
    private AnimationClipPlayable idlePlayable;

    private int currID;
    void Start()
    {
        idle.legacy = true; 
        animation.AddClip(idle, "Anim" + currID);
        animation.Play("Anim" + currID);
        currID++;
    }

    // Update is called once per frame
    void Update()
    {
        if (!animation.isPlaying)
        {
            animation.Play("Anim0");
        }
    }

    public void PlayAnim(AnimationClip clip)
    {
        clip.legacy = true; 
        animation.AddClip(clip, "Anim" + currID);
        animation.Play("Anim" + currID);
        currID++;
    }

    public void PlayAnim(int id)
    {
        
    }
}
