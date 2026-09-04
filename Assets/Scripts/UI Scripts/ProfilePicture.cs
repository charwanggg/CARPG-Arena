using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ProfilePicture : MonoBehaviour
{
    [SerializeField] private Transform anchor;
    [SerializeField] private Transform hidden;
    [SerializeField] private Transform container;
    [SerializeField] private float radius;
    [SerializeField] private GameObject ImagePrefab;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField, Min(0.01f)] private float toggleDuration = 0.25f;

    private Hero currentHero;
    private Dictionary<Hero, GameObject> HeroToImage;
    private Coroutine toggleRoutine;
    private GameObject transitioningOut;
    private GameObject transitioningIn;
    private Hero transitioningToHero;
    private Vector3 currentRestPosition;
    private Quaternion currentRestRotation;

    public void Initialize(PlayerController pc)
    {
        HeroToImage = new Dictionary<Hero, GameObject>();
        foreach (Hero hero in pc.ControllableCharacters)
        {
            GameObject img = Instantiate(ImagePrefab, container);
            img.GetComponent<Image>().sprite = hero.Icon;
            img.transform.position = hidden.position;
            img.SetActive(false);
            HeroToImage[hero] = img;
        } 

        pc.OnHeroChange += (a) => ToggleToHero(a);
    }

    public void ToggleToHero(Hero h)
    {
        if (h == null || HeroToImage == null || !HeroToImage.TryGetValue(h, out GameObject nextImage))
            return;

        if (toggleRoutine != null)
        {
            StopCoroutine(toggleRoutine);
            ResetInterruptedToggle();
        }

        // ResetInterruptedToggle completes the interrupted transition. Re-check
        // against that final state before starting the next transition.
        if (h == currentHero)
            return;

        // The first toggle establishes the portrait that subsequent toggles orbit out.
        if (currentHero == null || !HeroToImage.TryGetValue(currentHero, out GameObject currentImage))
        {
            RectTransform anchorRect = (RectTransform)anchor;
            RectTransform nextImageRect = nextImage.GetComponent<RectTransform>();
            nextImageRect.anchoredPosition = anchorRect.anchoredPosition + Vector2.up * radius;
            nextImage.transform.rotation = anchor.rotation;
            nextImage.SetActive(true);
            currentHero = h;
            return;
        }

        currentRestPosition = currentImage.transform.position;
        currentRestRotation = currentImage.transform.rotation;

        // Start east of the anchor, turned clockwise. A counter-clockwise quarter
        // orbit will restore both the old portrait's position and rotation.
        RectTransform incomingRect = nextImage.GetComponent<RectTransform>();
        RectTransform orbitAnchorRect = (RectTransform)anchor;
        incomingRect.anchoredPosition =
            orbitAnchorRect.anchoredPosition + Vector2.right * radius;
        nextImage.transform.rotation =
            Quaternion.AngleAxis(-90f, anchor.forward) * currentRestRotation;
        nextImage.SetActive(true);

        transitioningOut = currentImage;
        transitioningIn = nextImage;
        transitioningToHero = h;
        toggleRoutine = StartCoroutine(ToggleRoutine(h));

        nameText.text = h.Name;
    }

    private IEnumerator ToggleRoutine(Hero toggledTo)
    {
        float elapsed = 0f;
        float previousAngle = 0f;


        while (elapsed < toggleDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / toggleDuration);
            float angle = Mathf.SmoothStep(0f, 90f, progress);
            float angleDelta = angle - previousAngle;

            transitioningOut.transform.RotateAround(anchor.position, anchor.forward, angleDelta);
            transitioningIn.transform.RotateAround(anchor.position, anchor.forward, angleDelta);
            previousAngle = angle;

            yield return null;
        }

        // Remove any floating-point drift so the new portrait lands exactly where
        // the previous portrait began.
        transitioningIn.transform.position = currentRestPosition;
        transitioningIn.transform.rotation = currentRestRotation;

        transitioningOut.transform.position = hidden.position;
        transitioningOut.SetActive(false);
        currentHero = toggledTo;

        transitioningOut = null;
        transitioningIn = null;
        transitioningToHero = null;
        toggleRoutine = null;
    }

    private void ResetInterruptedToggle()
    {
        GameObject interruptedOutgoing = transitioningOut;
        GameObject interruptedIncoming = transitioningIn;
        Hero interruptedTargetHero = transitioningToHero;

        // Clear the transition state before touching either portrait so this
        // method always leaves the component ready to start another toggle.
        transitioningOut = null;
        transitioningIn = null;
        transitioningToHero = null;
        toggleRoutine = null;

        if (interruptedOutgoing != null && interruptedOutgoing != interruptedIncoming)
        {
            interruptedOutgoing.transform.position = hidden.position;
            interruptedOutgoing.SetActive(false);
        }

        if (interruptedIncoming != null)
        {
            interruptedIncoming.transform.position = currentRestPosition;
            interruptedIncoming.transform.rotation = currentRestRotation;
            interruptedIncoming.SetActive(true);
        }

        if (interruptedTargetHero != null)
            currentHero = interruptedTargetHero;
    }

    private void OnDisable()
    {
        if (toggleRoutine == null)
            return;

        StopCoroutine(toggleRoutine);
        ResetInterruptedToggle();
    }
}
