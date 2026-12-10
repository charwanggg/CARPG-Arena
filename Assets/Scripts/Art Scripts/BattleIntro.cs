using System.Collections;
using UnityEngine;

public class BattleIntro : MonoBehaviour
{
    public Transform cam;
    public CameraShot[] cameraShots;
    public float timeUntilCourseName;
    public BattleIntroText battleIntroText;

    public IEnumerator PlayBattleIntro(bool keepCameraActive = false)
    {
        if (cam == null)
        {
            Debug.LogWarning("Skipping BattleIntro because no intro camera is assigned.", this);
            yield break;
        }

        StartCoroutine(ShowCourseName());
        cam.gameObject.SetActive(true);
        if (cameraShots != null)
        {
            foreach (CameraShot shot in cameraShots)
            {
                if (shot == null || shot.start == null || shot.end == null) continue;
                yield return shot.PerformShot(cam);
            }
        }

        if (!keepCameraActive)
        {
            cam.gameObject.SetActive(false);
        }
    }

    public IEnumerator ShowCourseName()
    {
        yield return new WaitForSeconds(timeUntilCourseName);
        battleIntroText.Play();
    }
    
}

[System.Serializable]
public class CameraShot
{
    public Transform start;
    public Transform end;
    public float duration;
    public AnimationCurve animationCurve;

    public IEnumerator PerformShot(Transform cam)
    {
        float elapsedTime = 0f;
        Vector3 startPosition = start.position;
        Quaternion startRotation = start.rotation;
        Vector3 endPosition = end.position;
        Quaternion endRotation = end.rotation;

        cam.SetPositionAndRotation(startPosition, startRotation);

        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float t = Mathf.Clamp01(elapsedTime / duration);
            t = animationCurve != null && animationCurve.length > 0 ? animationCurve.Evaluate(t) : t;

            cam.SetPositionAndRotation(
                Vector3.Lerp(startPosition, endPosition, t),
                Quaternion.Slerp(startRotation, endRotation, t));

            yield return null;
        }

        cam.SetPositionAndRotation(endPosition, endRotation);
    }
}
