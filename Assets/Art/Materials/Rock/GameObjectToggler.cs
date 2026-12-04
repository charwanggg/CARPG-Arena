using UnityEngine;

public class GameObjectToggler : MonoBehaviour
{
    [SerializeField] private GameObject[] objectsToToggle;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        ToggleTo(curr);
    }

    private int curr = 0;
    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            curr = (curr + 1) % objectsToToggle.Length;
            ToggleTo(curr);
        }
    }

    private void ToggleTo(int index)
    {
        if (index < 0 || index >= objectsToToggle.Length) return;

        for (int i = 0; i < objectsToToggle.Length; i++)
        {
            objectsToToggle[i].SetActive(i == index);
        }
    }
}
