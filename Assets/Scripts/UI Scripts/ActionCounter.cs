using UnityEngine;

public class ActionCounter : MonoBehaviour
{
    [SerializeField] private GameObject aura;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void OnSelect()
    {
        aura.SetActive(true);
    }

    public void OnDeselect()
    {
        aura.SetActive(false);
    }
}
