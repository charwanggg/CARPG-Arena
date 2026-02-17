using UnityEngine;

public abstract class Indicator : MonoBehaviour
{
    public void Hide()
    {
        this.gameObject.SetActive(false);
    }

    public void Show()
    {
        this.gameObject.SetActive(true);
    }

    public virtual void Reset()
    {
        
    }
}