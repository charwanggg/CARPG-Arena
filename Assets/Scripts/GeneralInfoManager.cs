using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class GeneralInfoManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    [SerializeField] private SkillRegistry skillRegistry;
    [SerializeField] private WeaponRegistry weaponRegistry;
    [SerializeField] private ActorData defaultHuskActorData;
    public SkillRegistry SkillRegistry => skillRegistry;
    public WeaponRegistry WeaponRegistry => weaponRegistry;
    public ActorData DefaultHuskActorData => defaultHuskActorData;
    [SerializeField] private List<ActorData> actorDefinitions = new();
    public ActorData GetActorDefinition(string id)
    {
        return actorDefinitions.Find(actor => actor != null && actor.DefinitionID == id);
    }
    private static GeneralInfoManager instance;
    public static GeneralInfoManager Instance => instance;

    [SerializeField] private List<GeneralToken> generalTokens = new();
    private readonly Dictionary<Sprite, GameObject> skillTokens = new();

    [SerializeField] private GameObject ghost;
    public GameObject Ghost => ghost;
    
    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        DontDestroyOnLoad(gameObject);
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
        if (sprite == null) return GetToken("Skill");

        if (!skillTokens.TryGetValue(sprite, out GameObject token) || token == null)
        {
            // Token properties return templates that the UI clones.
            token = Instantiate(GetToken("Skill"), transform);
            token.GetComponent<Token>().SetIcon(sprite);
            skillTokens[sprite] = token;
        }
        return token;
    }

    public GameObject GetToken(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        foreach (GeneralToken token in generalTokens)
        {
            if (string.Equals(token.TokenName, name, StringComparison.Ordinal))
            {
                return token.TokenPrefab;
            }
        }
        return null;
    }
}


[System.Serializable]

public struct GeneralToken
{
    public string TokenName;
    public GameObject TokenPrefab;
}
