using UnityEngine;
using UnityEngine.UI;

public class Token : MonoBehaviour
{
    [SerializeField] private Image icon;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SetIcon(Sprite sprite)
    {
        icon.sprite = sprite;
    }
}
