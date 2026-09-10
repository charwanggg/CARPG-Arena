using System.Collections;
using UnityEngine;

public class BattleIntro : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Transform cam;
    public CameraShot[] cameraShots;
    public float timeUntilCourseName;
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

   public IEnumerator PlayBattleIntro()
    {
        StartCoroutine(ShowCourseName());
        cam.gameObject.SetActive(true);
        foreach (CameraShot shot in cameraShots)
        {
            yield return StartCoroutine(shot.PerformShot(cam));
        }
        cam.gameObject.SetActive(false);
    }

    public IEnumerator ShowCourseName()
    {
        yield return new WaitForSeconds(timeUntilCourseName);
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
            t = animationCurve.Evaluate(t);

            cam.SetPositionAndRotation(
                Vector3.Lerp(startPosition, endPosition, t),
                Quaternion.Slerp(startRotation, endRotation, t));

            yield return null;
        }

        cam.SetPositionAndRotation(endPosition, endRotation);
    }
}
