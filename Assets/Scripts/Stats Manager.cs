using UnityEngine;
using UnityEngine.Video;

public class StatsManager : MonoBehaviour
{
    public static StatsManager Instance;

    [Header("Stat Points")]
    public int VIT = 5;
    public int END = 5;
    public int STR = 5;
    public int DEX = 5;
    public int MAG = 5;
    public int DFS = 5;
    public int SPD = 5;
    public int RES = 5;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
}
