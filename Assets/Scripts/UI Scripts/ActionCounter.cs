using UnityEngine;

public class ActionCounter : MonoBehaviour
{
    [SerializeField] private GameObject aura;
    [SerializeField] private GameObject token;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void SetAuraActive(bool b)
    {
        aura.SetActive(b);
    }
    
    public void SetTokenActive(bool b)
    {
        token.SetActive(b);
        if (!b)
        {
            aura.SetActive(b);
        }
        
    }
}
