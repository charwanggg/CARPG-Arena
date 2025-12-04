using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using System.Collections;

public class CharacterAnimator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] Animation animation;
    public Animator animator;

    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private int activeInput = 0;
    private AnimationClipPlayable idlePlayable;

    private int currID;
    void Start()
    {
        animation.enabled = false;
        animator.enabled = true;
    }

    // Update is called once per frame
    void Update()
    {
        // if (!animation.isPlaying)
        // {
        //     animation.Play("Anim0");
        // }
    }

    public void PlayAnim(AnimationClip clip)
    {       
        StartCoroutine(PlayClipCoroutine(clip));
    }

    private IEnumerator PlayClipCoroutine(AnimationClip clip)
    {
        Debug.Log("Playing Animation Clip: " + clip.name); 
        animation.enabled = true;
        animator.enabled = false;
        clip.legacy = true; 
        animation.AddClip(clip, "Anim" + currID);
        animation.Play("Anim" + currID);
        currID++;
        yield return new WaitForSeconds(clip.length);
        animation.enabled = false;
        animator.enabled = true;
    }

    public void PlayAnim(int id)
    {
        
    }
}