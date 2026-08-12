using System.Collections;
using UnityEngine;

public abstract class Indicator : MonoBehaviour
{
    public virtual void Hide()
    {
        this.gameObject.SetActive(false);
    }

    public virtual void Show()
    {
        this.gameObject.SetActive(true);
    }

    public virtual void Reset()
    {
        
    }

    public virtual void MoveIndicator(Vector2Int boardPosition)
    {
    }

    public virtual void MoveIndicator(Vector3 worldPosition)
    {
    }

    public void HideAfterDelay(float delay)
    {
        StartCoroutine(HideAfterDelayCoroutine(delay));
    }
    private IEnumerator HideAfterDelayCoroutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        Hide();
    }
}
