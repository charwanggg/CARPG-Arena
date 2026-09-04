using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;

public class MiniAnimator : MonoBehaviour
{
    public Animator Animator;

    
    private AnimationMixerPlayable _mixer;
    private AnimationMixerPlayable _getsHitMixer;
    private AnimationLayerMixerPlayable _layerMixer;
    private PlayableGraph _graph;
    private AnimatorControllerPlayable _controllerPlayable;
    private AnimationClipPlayable _currentClipPlayable;
    private AnimationClip _rigIdleSourceClip;
    private AnimatorOverrideController _rigOverrideController;

    private float _blendDuration = 0.15f;
    // private float _blendTime = 0f;

    private bool _playingClip = false;

    [SerializeField] private List<HeroAnimation> Animations;

    [Header("Token Bottom")]
    [SerializeField, ColorUsage(true, true)] private Color blueTeam;
    [SerializeField, ColorUsage(true, true)] private Color redTeam;
    [SerializeField] private MeshRenderer meshRenderer;

    [Header("Gets Hit")]
    [SerializeField] private Transform shifter;
    [SerializeField] private float getsHitShakeStrength = 0.05f;
    [SerializeField] private float getsHitShakeFrequency = 7f;
    [SerializeField] private float getsHitShakeDamping = 7f;
    [SerializeField] private AnimationClip GetsHitFront;
    [SerializeField] private AnimationClip GetsHitBack;
    [SerializeField] private AnimationClip GetsHitLeft;
    [SerializeField] private AnimationClip GetsHitRight;

    [Header("Dodge")]
    [SerializeField] private AnimationCurve dodgeCurve;
    [SerializeField] private AnimationCurve returnCurve;


    [Header("Afterimages")]
    [SerializeField] private Afterimage afterimage;
    private float afterImageInterval;
    [SerializeField] private float afterImageDistance = 0.5f;
    private bool isProducingAfterImages;
    private Vector3 lastAfterImagePosition;
    private float lastAfterImageTime;

    [Header("Death")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private float deathForce;

    private AnimationClipPlayable _getsHitFrontPlayable;
    private AnimationClipPlayable _getsHitBackPlayable;
    private AnimationClipPlayable _getsHitLeftPlayable;
    private AnimationClipPlayable _getsHitRightPlayable;
    private Coroutine _getsHitRoutine;
    private bool nextHitStanceBreak;
    private Vector3 _shifterRestLocalPosition;
    private bool _hasShifterRestLocalPosition;

    private void OnValidate()
    {
        if (!Animator)
            Animator = GetComponentInChildren<Animator>();
    }

    private void Awake()
    {
        if (!Animator)
            Animator = GetComponent<Animator>();

        CacheShifterRestPosition();

        _graph = PlayableGraph.Create($"{gameObject.name} - ActionGraph");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);

        var output = AnimationPlayableOutput.Create(
            _graph,
            "AnimationOutput",
            Animator);

        _mixer = AnimationMixerPlayable.Create(_graph, 3);
        _getsHitMixer = AnimationMixerPlayable.Create(_graph, 4);
        _layerMixer = AnimationLayerMixerPlayable.Create(_graph, 2);

        _layerMixer.ConnectInput(0, _mixer, 0);
        _layerMixer.ConnectInput(1, _getsHitMixer, 0);
        _layerMixer.SetInputWeight(0, 1f);
        _layerMixer.SetInputWeight(1, 0f);

        output.SetSourcePlayable(_layerMixer);

        _controllerPlayable =
            AnimatorControllerPlayable.Create(
                _graph,
                Animator.runtimeAnimatorController);

        _mixer.ConnectInput(0, _controllerPlayable, 0);

        _mixer.SetInputWeight(0, 1f);
        _mixer.SetInputWeight(1, 0f);
        _mixer.SetInputWeight(2, 0f);

        Animator.runtimeAnimatorController = null;

        _graph.Play();
    }

    private Hero AssignedCharacter;
    public void Initialize(Hero h)
    {
        AssignedCharacter = h;

        switch(h.TeamID) {
            case 0: meshRenderer.material.SetColor("_Emission", blueTeam); break;
            case 1: meshRenderer.material.SetColor("_Emission", redTeam); break;
        }
    }

    void Start()
    {
    }
    
    void Update()
    {
        if (_playingClip && _currentClipPlayable.IsValid())
        {
            if (_currentClipPlayable.GetTime() >= _currentClipPlayable.GetDuration())
            {
                StopCurrentClip();
            }
        }

        if (isProducingAfterImages)
        {
            if (Time.time > lastAfterImageTime + afterImageInterval)
            {
                if ((shifter.position - lastAfterImagePosition).sqrMagnitude > afterImageDistance)
                {
                    Afterimage af = Instantiate(afterimage);
                    af.SetHero(AssignedCharacter);
                    af.transform.position = shifter.position;  
                    af.transform.rotation = Quaternion.LookRotation(AssignedCharacter.ObjectTransform.forward);
                    lastAfterImageTime = Time.time;
                }
            }
        }
    }

    public static AnimationClip PickClip(AnimationData anim, BasicWeapon weapon)
    {
        if (weapon.InHand == 0)
            return anim.Left;
        else
            return anim.Right;
    }

    public void PlayHeroAnimation(string name, IWeapon weapon)
    {
        var anim = Animations.Find(a => a.name == name);

        Debug.Log("Playing animation: " + name);

        if (anim != null)
        {
            Debug.Log("NOT NULL");

            var clip = PickClip(anim, weapon);
            PlayAnim(clip);
        }
    }

    public void PlayDeath()
    {
        StopAllCoroutines();
        Animator.enabled = false;

        // PhysX permits mesh colliders on a dynamic rigidbody only when they
        // are convex. Limit the conversion to shapes owned by this body so
        // unrelated child colliders are left untouched.
        foreach (MeshCollider meshCollider in rb.GetComponentsInChildren<MeshCollider>())
        {
            if (meshCollider.attachedRigidbody == rb && !meshCollider.convex)
                meshCollider.convex = true;
        }

        rb.isKinematic = false;

        float randomAngle = Random.Range(0f, Mathf.PI * 2f);
        Vector3 forceDirection = new Vector3(Mathf.Cos(randomAngle), 0f, Mathf.Sin(randomAngle));
        Vector3 forcePosition = rb.transform.position +
                                transform.up * 2.5f;

        rb.AddForceAtPosition(
            forceDirection * deathForce,
            forcePosition,
            ForceMode.Impulse);
        //StartCoroutine(ApplyDeathForce());
    }

    private Transform dodgeParent;
    private Coroutine _dodgeRoutine;

    public void PlayDodge(Actor attacker)
    {
        if (_dodgeRoutine != null)
        {
            isProducingAfterImages = false;
            StopCoroutine(_dodgeRoutine);
            ResetShifterPosition();
        }

        dodgeParent = AssignedCharacter.ObjectTransform;
        CacheShifterRestPosition();
        Vector3[] dodgePositions =
            BattleField.Instance.GetDodgePositions(AssignedCharacter.BoardPosition, attacker.BoardPosition);
        int positionIndex = Random.Range(0, dodgePositions.Length);
        float proximity = Mathf.Max(0.01f, BattleField.Instance.meter * 0.05f);

        // Battlefield positions describe the actor root. Preserve the visual
        // hierarchy's authored offset so the model does not drop to root level.
        Vector3 visualOffset = shifter.position - dodgeParent.position;
        Vector3 newPosition = dodgePositions[positionIndex] + visualOffset;
        while ((shifter.position - newPosition).sqrMagnitude
            <= proximity * proximity
            )
        {
            newPosition =
                dodgePositions[Random.Range(0, dodgePositions.Length)] + visualOffset;
        }

        _dodgeRoutine =
            StartCoroutine(DodgeToPosition(newPosition));
    }

    private IEnumerator DodgeToPosition(Vector3 dodgePosition)
    {
        SetAfterimages(true, 0.03f);
        lastAfterImagePosition = shifter.position;
        lastAfterImageTime = Time.time;

        const float dodgeDuration = 0.1f;
        const float holdDuration = 0.1f;
        const float returnDuration = 1f;

        Vector3 dodgeStart = shifter.position;
        float time = 0f;

        while (time < dodgeDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / dodgeDuration);
            float curvedT = dodgeCurve.Evaluate(t);
            shifter.position =
                Vector3.LerpUnclamped(dodgeStart, dodgePosition, curvedT);
            yield return null;
        }

        SetAfterimages(false);
        shifter.position = dodgePosition;
        yield return new WaitForSeconds(holdDuration);

        Vector3 returnStart = shifter.position;
        time = 0f;

        while (time < returnDuration)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / returnDuration);
            float curvedT = returnCurve.Evaluate(t);
            shifter.position = Vector3.LerpUnclamped(
                returnStart,
                GetShifterRestWorldPosition(),
                curvedT);
            yield return null;
        }

        ResetShifterPosition();
        _dodgeRoutine = null;

        
    }

    public void SetAfterimages(bool on, float timeInterval = 0.05f)
    {
        isProducingAfterImages = on;
        afterImageInterval = timeInterval;
    }

    public void PlayGetsHit(Transform objectTransform, Vector3 attackerPosition, float percentStrength)
    {
        
        if (!objectTransform || !InitializeGetsHitPlayables())
            return;

        if (nextHitDelay > 0)
        {
            StartCoroutine(WaitBeforePlayGetsHit(objectTransform, attackerPosition, percentStrength));
            return;
        }

        Vector3 damageDirection = attackerPosition - objectTransform.position;
        Vector3 localDir = new Vector3(
            Vector3.Dot(damageDirection, -objectTransform.forward),
            Vector3.Dot(damageDirection, objectTransform.up),
            Vector3.Dot(damageDirection, objectTransform.right)
        );

        Vector2 planarDir = new Vector2(localDir.x, localDir.z);
        if (planarDir.sqrMagnitude > Mathf.Epsilon)
            planarDir.Normalize();
        else
            planarDir = Vector2.up;

        float frontWeight = Mathf.Max(0f, planarDir.y);
        float backWeight = Mathf.Max(0f, -planarDir.y);
        float leftWeight = Mathf.Max(0f, -planarDir.x);
        float rightWeight = Mathf.Max(0f, planarDir.x);
        float directionalWeight =
            frontWeight + backWeight + leftWeight + rightWeight;

        // Debug.Log("f b l r :" + frontWeight + " " + backWeight + " " + leftWeight + " " + rightWeight);

        // Keep the directional mix normalized so percentStrength exclusively
        // controls the blend between the base animation and the hit reaction.
        frontWeight /= directionalWeight;
        backWeight /= directionalWeight;
        leftWeight /= directionalWeight;
        rightWeight /= directionalWeight;

        _getsHitMixer.SetInputWeight(0, frontWeight);
        _getsHitMixer.SetInputWeight(1, backWeight);
        _getsHitMixer.SetInputWeight(2, leftWeight);
        _getsHitMixer.SetInputWeight(3, rightWeight);

        _getsHitFrontPlayable.SetTime(0d);
        _getsHitBackPlayable.SetTime(0d);
        _getsHitLeftPlayable.SetTime(0d);
        _getsHitRightPlayable.SetTime(0d);

        float strength = nextHitStanceBreak ? 1f : Mathf.Clamp01(percentStrength);
        _layerMixer.SetInputWeight(1, strength);

        if (_getsHitRoutine != null)
        {
            StopCoroutine(_getsHitRoutine);
            ResetShifterPosition();
        }

        float duration = Mathf.Max(
            GetsHitFront.length,
            GetsHitBack.length,
            GetsHitLeft.length,
            GetsHitRight.length);
        
        _getsHitRoutine = StartCoroutine(BlendBackFromGetsHit(strength, duration));
    }

    private IEnumerator WaitBeforePlayGetsHit(Transform objectTransform, Vector3 attackerPosition, float percentStrength)
    {
        yield return new WaitForSecondsRealtime(nextHitDelay);
        nextHitDelay = 0f;
        PlayGetsHit(objectTransform, attackerPosition, 1f);
    }

    float nextHitDelay;
    public void NextHitNoShakeAndDelay()
    {
        nextHitStanceBreak = true;
        nextHitDelay = 0.7f;
    }

    private bool InitializeGetsHitPlayables()
    {
        if (_getsHitFrontPlayable.IsValid())
            return true;

        if (!GetsHitFront || !GetsHitBack || !GetsHitLeft || !GetsHitRight)
        {
            Debug.LogWarning(
                "All four Gets Hit animation clips must be assigned.",
                this);
            return false;
        }

        _getsHitFrontPlayable =
            AnimationClipPlayable.Create(_graph, GetsHitFront);
        _getsHitBackPlayable =
            AnimationClipPlayable.Create(_graph, GetsHitBack);
        _getsHitLeftPlayable =
            AnimationClipPlayable.Create(_graph, GetsHitLeft);
        _getsHitRightPlayable =
            AnimationClipPlayable.Create(_graph, GetsHitRight);

        _getsHitMixer.ConnectInput(0, _getsHitFrontPlayable, 0);
        _getsHitMixer.ConnectInput(1, _getsHitBackPlayable, 0);
        _getsHitMixer.ConnectInput(2, _getsHitLeftPlayable, 0);
        _getsHitMixer.ConnectInput(3, _getsHitRightPlayable, 0);

        return true;
    }

    private IEnumerator BlendBackFromGetsHit(float strength, float shakeDuration)
    {
        float shakeTime = 0f;
        Vector3 shakeDirection = Random.onUnitSphere;

        if (shifter)
        {
            CacheShifterRestPosition();
            shifter.localPosition =
                _shifterRestLocalPosition +
                shakeDirection * getsHitShakeStrength * strength;
        }

        while (shakeTime < shakeDuration)
        {
            shakeTime += Time.unscaledDeltaTime;

            if (shifter)
            {
                // Start displaced, overshoot the rest pose, and rapidly lose
                // energy like Smash's elastic hit reaction instead of snapping
                // to a new random position every few frames.
                float displacement =
                    getsHitShakeStrength *
                    strength *
                    Mathf.Exp(-getsHitShakeDamping * shakeTime) *
                    Mathf.Cos(2f * Mathf.PI * getsHitShakeFrequency * shakeTime);

                shifter.localPosition =
                    _shifterRestLocalPosition + shakeDirection * displacement;
            }

            yield return null;
        }

        ResetShifterPosition();
        
        float blendBackDur = nextHitStanceBreak ? 0.35f : _blendDuration;
        float time = 0f;
        while (time < blendBackDur)
        {
            time += Time.deltaTime;
            float t = Mathf.Clamp01(time / blendBackDur);
            _layerMixer.SetInputWeight(1, Mathf.Lerp(strength, 0f, t));
            yield return null;
        }

        nextHitStanceBreak = false;
        _layerMixer.SetInputWeight(1, 0f);
        _getsHitRoutine = null;
    }

    private void CacheShifterRestPosition()
    {
        if (!shifter || _hasShifterRestLocalPosition)
            return;

        _shifterRestLocalPosition = shifter.localPosition;
        _hasShifterRestLocalPosition = true;
    }

    private void ResetShifterPosition()
    {
        if (shifter && _hasShifterRestLocalPosition)
            shifter.localPosition = _shifterRestLocalPosition;
    }

    private Vector3 GetShifterRestWorldPosition()
    {
        if (!shifter || !_hasShifterRestLocalPosition)
            return shifter ? shifter.position : Vector3.zero;

        return shifter.parent
            ? shifter.parent.TransformPoint(_shifterRestLocalPosition)
            : _shifterRestLocalPosition;
    }

    public void PlayAnimByName(string name, bool isLeft = false)
    {
        HeroAnimation anim = Animations.Find(a => a.name == name);
        PlayAnim(anim.clip);
    }

    public static AnimationClip PickClip(HeroAnimation anim, IWeapon weapon)
    {
        return anim.clip;
    }

    private int _currentSlot = -1; // 1 or 2

    private AnimationClipPlayable _slot1Clip;
    private AnimationClipPlayable _slot2Clip;

    private Coroutine _blendRoutine;

    public void PlayAnim(
        AnimationClip clip,
        float blendDuration = 0.15f,
        AnimationCurve blendCurve = null)
    {
        if (blendCurve == null)
        {
            blendCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
        }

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

            Debug.Log(
                "Current slot: " +
                _currentSlot +
                ", target slot: " +
                targetSlot);
        }

        var newPlayable = AnimationClipPlayable.Create(_graph, clip);
        newPlayable.SetDuration(clip.length);

        SafeDisconnect(targetSlot);

        _mixer.SetInputWeight(targetSlot, 0f);
        _mixer.ConnectInput(targetSlot, newPlayable, 0);

        if (_blendRoutine != null)
            StopCoroutine(_blendRoutine);

        _currentClipPlayable = newPlayable;
        _playingClip = true;

        if (_currentSlot == -1)
        {
            _blendRoutine = StartCoroutine(
                BlendFromController(
                    targetSlot,
                    newPlayable,
                    blendDuration,
                    blendCurve));
        }
        else
        {
            _blendRoutine = StartCoroutine(
                BlendSlots(
                    _currentSlot,
                    targetSlot,
                    newPlayable,
                    blendDuration,
                    blendCurve));
        }
    }

    private IEnumerator BlendFromController(
        int toSlot,
        AnimationClipPlayable newPlayable,
        float duration,
        AnimationCurve blendCurve)
    {
        float time = 0f;

        _mixer.SetInputWeight(toSlot == 1 ? 2 : 1, 0f);

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / duration);
            float realT = blendCurve.Evaluate(t);

            _mixer.SetInputWeight(0, 1f - realT);
            _mixer.SetInputWeight(toSlot, realT);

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
        float duration,
        AnimationCurve blendCurve)
    {
        float time = 0f;

        _mixer.SetInputWeight(0, 0f);

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / duration);
            float realT = blendCurve.Evaluate(t);

            _mixer.SetInputWeight(fromSlot, 1f - realT);
            _mixer.SetInputWeight(toSlot, realT);

            yield return null;
        }

        _mixer.SetInputWeight(fromSlot, 0f);
        _mixer.SetInputWeight(toSlot, 1f);

        SafeDisconnect(fromSlot);

        if (fromSlot == 1 && _slot1Clip.IsValid())
        {
            _slot1Clip.Destroy();
            _slot1Clip = default;
        }
        else if (fromSlot == 2 && _slot2Clip.IsValid())
        {
            _slot2Clip.Destroy();
            _slot2Clip = default;
        }

        SafeDisconnect(fromSlot);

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
        if (!_playingClip)
            return;

        _playingClip = false;

        if (_blendRoutine != null)
            StopCoroutine(_blendRoutine);

        _blendRoutine = StartCoroutine(BlendBack());
    }
    public static void SetIdle(Animator RigAnimator, AnimationClip clip)
    {
        if (!RigAnimator || !clip)
            return;

        var controller = RigAnimator.runtimeAnimatorController;
        if (!controller)
            return;


        var defaultStateClips = RigAnimator.GetCurrentAnimatorClipInfo(0);
        var _rigIdleSourceClip = defaultStateClips[0].clip;

        AnimatorOverrideController _rigOverrideController =
                controller as AnimatorOverrideController ??
                new AnimatorOverrideController(controller);

        _rigOverrideController[_rigIdleSourceClip] = clip;
        RigAnimator.runtimeAnimatorController = _rigOverrideController;
        RigAnimator.Rebind();
        RigAnimator.Update(0f); 
    }
    private IEnumerator BlendBack()
    {
        if (_blendRoutine != null)
        {
            StopCoroutine(_blendRoutine);
            _blendRoutine = null;
        }

        int slot = _currentSlot;

        if (slot != 1 && slot != 2)
            yield break;

        float time = 0f;

        while (time < _blendDuration)
        {
            time += Time.deltaTime;

            float t = Mathf.Clamp01(time / _blendDuration);

            _mixer.SetInputWeight(0, t);
            _mixer.SetInputWeight(slot, 1f - t);

            // Make sure the unused slot is not contributing
            _mixer.SetInputWeight(slot == 1 ? 2 : 1, 0f);

            yield return null;
        }

        _mixer.SetInputWeight(0, 1f);
        _mixer.SetInputWeight(1, 0f);
        _mixer.SetInputWeight(2, 0f);

        SafeDisconnect(slot);

        if (slot == 1 && _slot1Clip.IsValid())
        {
            _slot1Clip.Destroy();
            _slot1Clip = default;
        }
        else if (slot == 2 && _slot2Clip.IsValid())
        {
            _slot2Clip.Destroy();
            _slot2Clip = default;
        }

        _currentSlot = -1;
        _currentClipPlayable = default;
    }

    private void OnDisable()
    {
        ResetShifterPosition();
    }

    private void OnDestroy()
    {
        if (_graph.IsValid())
            _graph.Destroy();
    }
}

[System.Serializable]
public class HeroAnimation
{
    public string name;
    public AnimationClip clip;
}
