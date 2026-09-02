using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ReactionProfilePic : MonoBehaviour
{
    [SerializeField] private Image image;
    [SerializeField] private CanvasGroup cg;
    public void Initialize(Hero husk)
    {
        image.sprite = husk.Icon;
    }

    Coroutine FadeDarkCo;
    public void SetOpaque(bool b)
    {
        if (b)
        {
            if (FadeDarkCo != null)
            {
                StopCoroutine(FadeDarkCo);
                FadeDarkCo = null;
            }
            Debug.Log("We are brightened");
            cg.alpha = 1f;
        }
        else
        {
            if (FadeDarkCo != null)
            {
                return;
            }

            // Coroutines cannot start while this component is inactive. Apply the
            // final state immediately when setup happens before activation.
            if (!isActiveAndEnabled)
            {
                cg.alpha = 0.25f;
                return;
            }

            FadeDarkCo = StartCoroutine(FadeDark());
        }
        
    }

    private void OnDisable()
    {
        // Unity stops this coroutine when the GameObject is disabled.
        FadeDarkCo = null;
    }

    private IEnumerator FadeDark()
    {
        Debug.Log("WE ARE DARKENED");
        float elapsed = 0f;
        float duration = 0.25f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float alpha = Mathf.Lerp(1f, 0.25f, t);
            cg.alpha = alpha;

            elapsed += Time.deltaTime;
            yield return null;
        }
        cg.alpha = 0.25f;
        Debug.Log("FADED DARK");
        FadeDarkCo = null;
    }
}

