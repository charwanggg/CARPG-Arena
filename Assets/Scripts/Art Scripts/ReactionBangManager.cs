using UnityEngine;

public class ReactionBangManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public static ReactionBangManager Instance;
    void Awake()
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
    [SerializeField] private GameObject reactionBangPrefab;
    
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void CreateReactionBang(Vector3 position, IReaction reaction)
    {
        GameObject g = Instantiate(reactionBangPrefab, position, Quaternion.identity);
        g.GetComponent<ReactionBang>().InitializeBang(reaction);
    }
}
