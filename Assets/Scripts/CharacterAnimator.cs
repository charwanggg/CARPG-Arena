using UnityEngine;

public class CharacterAnimator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] Animation animation;
    private int currID;
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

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
