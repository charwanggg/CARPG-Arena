using UnityEngine;
using UnityEngine.UI;

public class TokenManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private static TokenManager instance;
    public static TokenManager Instance => instance;

    [SerializeField] private GameObject attackToken;
    public GameObject AttackToken => attackToken;

    [SerializeField] private GameObject moveToken;
    public GameObject MoveToken => moveToken;

    [SerializeField] private GameObject skillToken;
    public GameObject SkillToken => skillToken;

    [SerializeField] private GameObject blockToken;
    public GameObject BlockToken => blockToken;

    [SerializeField] private GameObject dodgeToken;
    public GameObject DodgeToken => dodgeToken;
    [SerializeField] private GameObject parryToken;
    public GameObject ParryToken => parryToken;
    [SerializeField] private GameObject genericToken;
    public GameObject GenericToken => genericToken;

    [SerializeField] private GameObject ghost;
    public GameObject Ghost => ghost;
    [SerializeField] private StunParticles stunVFX;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public GameObject MakeSkillToken(Sprite sprite)
    {
        GameObject token = Instantiate(skillToken, transform);
        token.GetComponent<Token>().SetIcon(sprite);
        return token;
    }
}
