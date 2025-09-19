using System.Collections;
using UnityEngine;

public class PlayerSwapper : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private DuelManager dm;
    public PlayerController[] playerControllers;
    private PlayerController currActive;
    void Start()
    {
        dm = DuelManager.Instance;
        foreach (PlayerController p in playerControllers)
        {
            p.InitializeController();
        }
        foreach (PlayerController pc in playerControllers)
        {
            pc.SetEnabled(false);
        }
        // StartCoroutine(initialize());
        
    }
    private IEnumerator initialize()
    {
        yield return new WaitForEndOfFrame();
        foreach (PlayerController p in playerControllers)
        {
            p.InitializeController();
        }
    }
    // Update is called once per frame
    void Update()
    {
        for (int i = 0; i < dm.PlayerArray().Length; i++)
        {
            if (Input.GetKeyUp(KeyCode.Alpha1 + i))
            {
                for (int j = 0; j < dm.PlayerArray().Length; j++) 
                {
                    if (i != j) {
                        playerControllers[j].SetEnabled(false);
                    } else {
                        playerControllers[j].SetEnabled(true);
                    }
                }
                Debug.Log("Switching to Character " + i);
            }
        }
    }
    
    //Some message sending method to DuelManager
}
