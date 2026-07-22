using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public class CharacterAnimator : MonoBehaviour
{
    public Animator Animator;

    [Header("Masks")]
    [SerializeField] private AvatarMask lowerBodyMask;
    [SerializeField] private AvatarMask upperBodyMask;

    [Header("Default Blend Durations")]
    [SerializeField] private float upperBodyBlendDuration = 0.15f;
    [SerializeField] private float lowerBodyBlendDuration = 0.5f;

    [SerializeField] private AnimationCurve BlendBackCurve =
        AnimationCurve.Linear(0f, 0f, 1f, 1f);

    private PlayableGraph _graph;
    private AnimatorControllerPlayable _controllerPlayable;
    private AnimationLayerMixerPlayable _layerMixer;
    private BodyLayer _lowerBody;
    private BodyLayer _upperBody;

    private void OnValidate()
    {
        if (!Animator)
            Animator = GetComponentInChildren<Animator>();
    }

    private void Awake()
    {
        if (!Animator)
            Animator = GetComponentInChildren<Animator>();

        CreateGraph();
    }
    private void CreateGraph()
    {
        _graph = PlayableGraph.Create($"{gameObject.name} - ActionGraph");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

        AnimationPlayableOutput output =
            AnimationPlayableOutput.Create(_graph, "AnimationOutput", Animator);

        // Layer 0 is the Animator Controller. Layers 1 and 2 replace only the
        // transforms enabled in their respective avatar masks.
        _layerMixer = AnimationLayerMixerPlayable.Create(_graph, 3);
        _controllerPlayable = AnimatorControllerPlayable.Create(
            _graph,
            Animator.runtimeAnimatorController
        );

        _graph.Connect(_controllerPlayable, 0, _layerMixer, 0);
        _layerMixer.SetInputWeight(0, 1f);

        _lowerBody = new BodyLayer(
            this,
            _graph,
            _layerMixer,
            layerIndex: 1,
            defaultBlendDuration: lowerBodyBlendDuration,
            blendBackCurve: BlendBackCurve
        );

        _upperBody = new BodyLayer(
            this,
            _graph,
            _layerMixer,
            layerIndex: 2,
            defaultBlendDuration: upperBodyBlendDuration,
            blendBackCurve: BlendBackCurve
        );

        if (lowerBodyMask)
            _layerMixer.SetLayerMaskFromAvatarMask(1, lowerBodyMask);

        if (upperBodyMask)
            _layerMixer.SetLayerMaskFromAvatarMask(2, upperBodyMask);

        _layerMixer.SetLayerAdditive(1, false);
        _layerMixer.SetLayerAdditive(2, false);

        output.SetSourcePlayable(_layerMixer);
        Animator.runtimeAnimatorController = null;
        _graph.Play();
    }

    private void Update()
    {
        _lowerBody.Update();
        _upperBody.Update();
    }

    public void PlayAnim(
        AnimationClip clip,
        float blendUpperDuration = -1f,
        float blendLowerDuration = -1f,
        AnimationCurve blendCurve = null)
    {
        if (blendUpperDuration < 0f)
            blendUpperDuration = upperBodyBlendDuration;

        if (blendLowerDuration < 0f)
            blendLowerDuration = lowerBodyBlendDuration;

        PlayUpperBody(clip, blendUpperDuration, blendCurve);
        PlayLowerBody(clip, blendLowerDuration, blendCurve);
    }

    public void PlayLowerBody(
        AnimationClip clip,
        float blendDuration = -1f,
        AnimationCurve blendCurve = null)
    {
        _lowerBody.Play(clip, blendDuration, blendCurve);
    }

    public void PlayUpperBody(
        AnimationClip clip,
        float blendDuration = -1f,
        AnimationCurve blendCurve = null)
    {
        _upperBody.Play(clip, blendDuration, blendCurve);
    }

    public void StopLowerBody(float blendDuration = -1f)
    {
        _lowerBody.Stop(blendDuration);
    }

    public void StopUpperBody(float blendDuration = -1f)
    {
        _upperBody.Stop(blendDuration);
    }

    public void PlaySplitAnimation(
        AnimationClip lowerClip,
        AnimationClip upperClip,
        float lowerBlendDuration = -1f,
        float upperBlendDuration = -1f)
    {
        if (lowerClip)
            PlayLowerBody(lowerClip, lowerBlendDuration);

        if (upperClip)
            PlayUpperBody(upperClip, upperBlendDuration);
    }

    public static AnimationClip PickClip(AnimationData animation, IWeapon weapon)
    {
        return weapon.InHand == 0 ? animation.Left : animation.Right;
    }

    private void OnDestroy()
    {
        if (_graph.IsValid())
            _graph.Destroy();
    }

    private sealed class BodyLayer
    {
        private readonly MonoBehaviour _owner;
        private readonly PlayableGraph _graph;
        private readonly AnimationLayerMixerPlayable _layerMixer;
        private readonly int _layerIndex;
        private readonly float _defaultBlendDuration;
        private readonly AnimationCurve _blendBackCurve;
        private readonly AnimationMixerPlayable _clipMixer;
        private readonly AnimationClipPlayable[] _slots = new AnimationClipPlayable[2];

        private AnimationClipPlayable _currentClip;
        private int _currentSlot = -1;
        private Coroutine _blendRoutine;
        private bool _playing;

        public BodyLayer(
            MonoBehaviour owner,
            PlayableGraph graph,
            AnimationLayerMixerPlayable layerMixer,
            int layerIndex,
            float defaultBlendDuration,
            AnimationCurve blendBackCurve)
        {
            _owner = owner;
            _graph = graph;
            _layerMixer = layerMixer;
            _layerIndex = layerIndex;
            _defaultBlendDuration = defaultBlendDuration;
            _blendBackCurve = blendBackCurve ??
                AnimationCurve.Linear(0f, 0f, 1f, 1f);

            _clipMixer = AnimationMixerPlayable.Create(graph, 2);
            _graph.Connect(_clipMixer, 0, _layerMixer, _layerIndex);

            _clipMixer.SetInputWeight(0, 0f);
            _clipMixer.SetInputWeight(1, 0f);
            _layerMixer.SetInputWeight(_layerIndex, 0f);
        }

        public void Update()
        {
            if (!_playing || !_currentClip.IsValid())
                return;

            if (_currentClip.GetTime() >= _currentClip.GetDuration())
                Stop();
        }

        public void Play(
            AnimationClip clip,
            float blendDuration = -1f,
            AnimationCurve blendCurve = null)
        {
            if (!clip)
                return;

            if (blendDuration < 0f)
                blendDuration = _defaultBlendDuration;

            if (blendCurve == null)
                blendCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

            if (_blendRoutine != null)
            {
                _owner.StopCoroutine(_blendRoutine);
                _blendRoutine = null;
            }

            int fromSlot = _currentSlot;
            int targetSlot = fromSlot == 0 ? 1 : 0;

            // When a blend is interrupted, discard the oldest pose. The most
            // recently requested clip remains the source for the next blend.
            DisconnectAndDestroy(targetSlot);

            AnimationClipPlayable newPlayable =
                AnimationClipPlayable.Create(_graph, clip);

            newPlayable.SetDuration(clip.length);
            newPlayable.SetTime(0d);
            newPlayable.SetSpeed(1d);

            _graph.Connect(newPlayable, 0, _clipMixer, targetSlot);
            _clipMixer.SetInputWeight(targetSlot, 0f);
            _slots[targetSlot] = newPlayable;

            _currentSlot = targetSlot;
            _currentClip = newPlayable;
            _playing = true;

            _blendRoutine = _owner.StartCoroutine(
                BlendTo(fromSlot, targetSlot, blendDuration, blendCurve)
            );
        }

        public void Stop(float blendDuration = -1f)
        {
            if (_currentSlot == -1)
                return;

            if (blendDuration < 0f)
                blendDuration = _defaultBlendDuration;

            _playing = false;

            if (_blendRoutine != null)
                _owner.StopCoroutine(_blendRoutine);

            _blendRoutine = _owner.StartCoroutine(BlendOut(blendDuration));
        }

        private IEnumerator BlendTo(
            int fromSlot,
            int targetSlot,
            float duration,
            AnimationCurve curve)
        {
            float startingLayerWeight =
                _layerMixer.GetInputWeight(_layerIndex);
            float startingFromWeight = fromSlot >= 0
                ? _clipMixer.GetInputWeight(fromSlot)
                : 0f;
            float time = 0f;

            while (duration > 0f && time < duration)
            {
                time += Time.deltaTime;
                float weight = curve.Evaluate(Mathf.Clamp01(time / duration));

                _layerMixer.SetInputWeight(
                    _layerIndex,
                    Mathf.Lerp(startingLayerWeight, 1f, weight)
                );

                if (fromSlot >= 0)
                {
                    _clipMixer.SetInputWeight(
                        fromSlot,
                        Mathf.Lerp(startingFromWeight, 0f, weight)
                    );
                }

                _clipMixer.SetInputWeight(targetSlot, weight);
                yield return null;
            }

            _layerMixer.SetInputWeight(_layerIndex, 1f);
            _clipMixer.SetInputWeight(targetSlot, 1f);

            if (fromSlot >= 0)
            {
                _clipMixer.SetInputWeight(fromSlot, 0f);
                DisconnectAndDestroy(fromSlot);
            }

            _blendRoutine = null;
        }

        private IEnumerator BlendOut(float duration)
        {
            float startingWeight =
                _layerMixer.GetInputWeight(_layerIndex);
            float time = 0f;

            while (duration > 0f && time < duration)
            {
                time += Time.deltaTime;
                float normalizedTime = Mathf.Clamp01(time / duration);
                float curveWeight = _blendBackCurve.Evaluate(normalizedTime);

                _layerMixer.SetInputWeight(
                    _layerIndex,
                    Mathf.Lerp(startingWeight, 0f, curveWeight)
                );

                yield return null;
            }

            _layerMixer.SetInputWeight(_layerIndex, 0f);
            _clipMixer.SetInputWeight(0, 0f);
            _clipMixer.SetInputWeight(1, 0f);
            DisconnectAndDestroy(0);
            DisconnectAndDestroy(1);

            _currentSlot = -1;
            _currentClip = default;
            _blendRoutine = null;
        }

        private void DisconnectAndDestroy(int slot)
        {
            if (_clipMixer.GetInput(slot).IsValid())
                _clipMixer.DisconnectInput(slot);

            if (_slots[slot].IsValid())
                _slots[slot].Destroy();

            _slots[slot] = default;
        }
    }
}
