using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using System.Collections;
using System.Collections.Generic;

public class CharacterAnimator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] Animation animation;
    public Animator animator;
    private PlayableGraph graph;
    private AnimationMixerPlayable mixer;
    private int activeInput = 0;
    private AnimationClipPlayable idlePlayable;
    private Dictionary<AnimationClip, int> animationIDs;
    private Coroutine active;

    private int currID;
    void Start()
    {
        animation.enabled = false;
        animator.enabled = true;
        animationIDs = new Dictionary<AnimationClip, int>();
    }

    void Update()
    {
    }

    public void PlayAnim(AnimationClip clip)
    {       
        if (active != null) StopCoroutine(active);
        if (animationIDs.TryGetValue(clip, out int ID))
        {
            Debug.Log("Playing Existing Clip " + ID);
            active = StartCoroutine(PlayClipCoroutine("Anim" + ID));
        } 
        else
        {
            string id = "Anim" + currID;
            clip.legacy = true;
            animationIDs[clip] = currID;
            animation.AddClip(clip, id);
            currID++;
            active = StartCoroutine(PlayClipCoroutine(id));
        }  
    }

    private IEnumerator PlayClipCoroutine(string id)
    {
        animation.enabled = true;
        animator.enabled = false;
        Debug.Log("Playing: " + id);
        animation.Stop();
        animation.Play(id);
        yield return new WaitForSeconds(animation.GetClip(id).length);
        animation.enabled = false;
        animator.enabled = true;
    }
}