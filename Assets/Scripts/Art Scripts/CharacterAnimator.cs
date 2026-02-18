using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using System.Collections;
using System.Collections.Generic;

public class CharacterAnimator : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    // [SerializeField] Animation animation;
    // public Animator animator;
    // private PlayableGraph graph;
    // private AnimationMixerPlayable mixer;
    // private int activeInput = 0;
    // private AnimationClipPlayable idlePlayable;
    // private Dictionary<AnimationClip, int> animationIDs;
    // private Coroutine active;
    // ANIMATION REWORK
    public Animator Animator;  
    private AnimationMixerPlayable _mixer;
    private AnimationClipPlayable _clip;
    private PlayableGraph _graph;
    private AnimatorControllerPlayable _controllerPlayable;
    private AnimationClipPlayable _currentClipPlayable;
    private float _blendDuration = 0.15f;
    private float _blendTime = 0f;
    private bool _isBlending = false;
    private bool _playingClip = false;

    private void OnValidate()
    {
        if (!Animator) Animator = GetComponentInChildren<Animator>();
    }
    private void Awake()
    {
        if (!Animator) Animator = GetComponent<Animator>();

        _graph = PlayableGraph.Create($"{gameObject.name} - ActionGraph");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

        var output = AnimationPlayableOutput.Create(_graph, "AnimationOutput", Animator);

        _mixer = AnimationMixerPlayable.Create(_graph, 3);
        output.SetSourcePlayable(_mixer);

        _controllerPlayable =
            AnimatorControllerPlayable.Create(_graph, Animator.runtimeAnimatorController);

        _mixer.ConnectInput(0, _controllerPlayable, 0);
        _mixer.SetInputWeight(0, 1f);
        _mixer.SetInputWeight(1, 0f);

        Animator.runtimeAnimatorController = null;

        _graph.Play();
    }

    private int currID;
    void Start()
    {
        // animation.enabled = false;
        // animator.enabled = true;
        // animationIDs = new Dictionary<AnimationClip, int>();
    }

    void Update()
    {
        if (_isBlending)
        {
            _blendTime += Time.deltaTime;
            float t = Mathf.Clamp01(_blendTime / _blendDuration);

            _mixer.SetInputWeight(0, 1f - t);
            _mixer.SetInputWeight(_currentSlot, t);

            if (t >= 1f)
            {
                _isBlending = false;
                _playingClip = true;
            }
        }

        if (_playingClip && _currentClipPlayable.IsValid())
        {
            if (_currentClipPlayable.GetTime() >= _currentClipPlayable.GetDuration())
            {
                StopCurrentClip();
            }
        }
    }

    private int _currentSlot = -1; // 1 or 2
    private AnimationClipPlayable _slot1Clip;
    private AnimationClipPlayable _slot2Clip;
    private Coroutine _blendRoutine;
    public void PlayAnim(AnimationClip clip, float blendDuration = 0.15f)
    {
        int targetSlot;

        if (_currentSlot == -1)
        {
            // No clip playing → blend from controller
            targetSlot = 1;
        }
        else
        {
            // Ping pong
            targetSlot = (_currentSlot == 1) ? 2 : 1;
        }

        var newPlayable = AnimationClipPlayable.Create(_graph, clip);
        newPlayable.SetDuration(clip.length);

        SafeDisconnect(targetSlot);
        _mixer.ConnectInput(targetSlot, newPlayable, 0);
        _mixer.SetInputWeight(targetSlot, 0f);

        if (_blendRoutine != null)
            StopCoroutine(_blendRoutine);

        if (_currentSlot == -1)
        {
            // Blend from controller (slot 0) → targetSlot
            _blendRoutine = StartCoroutine(BlendFromController(targetSlot, newPlayable, blendDuration));
        }
        else
        {
            // Blend from currentSlot → targetSlot
            _blendRoutine = StartCoroutine(BlendSlots(_currentSlot, targetSlot, newPlayable, blendDuration));
        }
    }

    private IEnumerator BlendFromController(int toSlot, AnimationClipPlayable newPlayable, float duration)
    {
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);

            _mixer.SetInputWeight(0, 1f - t); // controller
            _mixer.SetInputWeight(toSlot, t);

            yield return null;
        }

        _mixer.SetInputWeight(0, 0f);
        _mixer.SetInputWeight(toSlot, 1f);

        if (toSlot == 1)
            _slot1Clip = newPlayable;
        else
            _slot2Clip = newPlayable;

        _currentSlot = toSlot;
        _blendRoutine = null;
    }

    private IEnumerator BlendSlots(
    int fromSlot,
    int toSlot,
    AnimationClipPlayable newPlayable,
    float duration)
    {
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / duration);

            _mixer.SetInputWeight(fromSlot, 1f - t);
            _mixer.SetInputWeight(toSlot, t);

            yield return null;
        }

        // Blend finished
        _mixer.SetInputWeight(fromSlot, 0f);
        _mixer.SetInputWeight(toSlot, 1f);

        // Destroy old clip
        if (fromSlot == 1 && _slot1Clip.IsValid())
        {
            _slot1Clip.Destroy();
        }
        else if (fromSlot == 2 && _slot2Clip.IsValid())
        {
            _slot2Clip.Destroy();
        }

        SafeDisconnect(fromSlot);

        // Assign new slot clip
        if (toSlot == 1)
            _slot1Clip = newPlayable;
        else
            _slot2Clip = newPlayable;

        _currentSlot = toSlot;

        _blendRoutine = null;
    }
    private void SafeDisconnect(int slot)
    {
        if (_mixer.GetInput(slot).IsValid())
        {
            _mixer.DisconnectInput(slot);
        }
    }

    private void StopCurrentClip()
    {
        _playingClip = false;
        _blendTime = 0f;
        _isBlending = true;

        StartCoroutine(BlendBack());
    }

    private System.Collections.IEnumerator BlendBack()
    {
        float time = 0f;

        while (time < _blendDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / _blendDuration);

            _mixer.SetInputWeight(0, t);
            _mixer.SetInputWeight(_currentSlot, 1f - t);

            yield return null;
        }

        _mixer.DisconnectInput(1);

        if (_currentClipPlayable.IsValid())
            _currentClipPlayable.Destroy();

        _mixer.SetInputWeight(0, 1f);
        _mixer.SetInputWeight(1, 0f);
    }

    private void OnDestroy()
    {
        if (_graph.IsValid())
            _graph.Destroy();
    }

    // public void PlayAnim(AnimationClip clip)
    // {       
    //     if (active != null) StopCoroutine(active);
    //     if (animationIDs.TryGetValue(clip, out int ID))
    //     {
    //         Debug.Log("Playing Existing Clip " + ID);
    //         active = StartCoroutine(PlayClipCoroutine("Anim" + ID));
    //     } 
    //     else
    //     {
    //         string id = "Anim" + currID;
    //         clip.legacy = true;
    //         animationIDs[clip] = currID;
    //         animation.AddClip(clip, id);
    //         currID++;
    //         active = StartCoroutine(PlayClipCoroutine(id));
    //     }  
    // }

    // private IEnumerator PlayClipCoroutine(string id)
    // {
    //     animation.enabled = true;
    //     animator.enabled = false;
    //     Debug.Log("Playing: " + id);
    //     animation.Stop();
    //     animation.Play(id);
    //     yield return new WaitForSeconds(animation.GetClip(id).length);
    //     animation.enabled = false;
    //     animator.enabled = true;
    // }
}