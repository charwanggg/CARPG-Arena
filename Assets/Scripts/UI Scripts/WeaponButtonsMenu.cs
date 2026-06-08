using UnityEngine;

public class WeaponButtonsMenu : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Transform actionsContainer;
    [SerializeField] private Transform reactionsContainer;

    [Header("Prefabs")]
    [SerializeField] private GameObject weaponInfoPrefab;
    [SerializeField] private GameObject basicAttackPrefab;
    [SerializeField] private GameObject skillCardPrefab;
    [SerializeField] private GameObject reactionCardPrefab;

    public SelectableButtonGroup buttonGroupActions;
    private PlayerController pc;
    private IWeapon weapon;
    private bool initialized = false;
    public void Initialize(IWeapon w, PlayerController p)
    {
        pc = p;
        weapon = w;
        InitializeActions();
        InitializeReactions();
        initialized = true;
        pc.AssignedCharacter.OnTurnPrompt += OnEnable;
    }

    public void InitializeActions()
    {
        GameObject winfoGameObject = Instantiate(weaponInfoPrefab, actionsContainer);
        winfoGameObject.GetComponent<WeaponInfoCard>().InitializeCard(weapon);

        GameObject baInfoGameObject = Instantiate(basicAttackPrefab, actionsContainer);
        baInfoGameObject.GetComponent<BasicAttackButton>().InitializeCard(pc, weapon);

        buttonGroupActions.AddButton(baInfoGameObject.GetComponent<SelectableButton>());

        int i = 1;
        foreach (ISkillObj skillObj in weapon.SkillObjs)
        {
            GameObject skillInfoGameObject = Instantiate(skillCardPrefab, actionsContainer);
            SelectableButton selectableButton = skillInfoGameObject.GetComponent<SelectableButton>();
            buttonGroupActions.AddButton(selectableButton);
            skillInfoGameObject.GetComponent<SkillButton>().InitializeCard(pc, weapon, i);
            i++;
        }      
    }

    public void InitializeReactions()
    {
        GameObject blockInfo = Instantiate(reactionCardPrefab, reactionsContainer);
        string bN = ((int)(weapon.BlockNegation * 100)) + "%";
        blockInfo.GetComponent<ReactionButton>().InitializeCard(pc, weapon, 0);

        // GameObject dodgeInfo = Instantiate(reactionCardPrefab, reactionsContainer);
        // dodgeInfo.GetComponent<ReactionButton>().InitializeCard(pc, weapon, 1);
        
        GameObject parryInfo = Instantiate(reactionCardPrefab, reactionsContainer);
        parryInfo.GetComponent<ReactionButton>().InitializeCard(pc, weapon, 2);

        int counter = 3;
        foreach (IReactionSkillObj skillObj in weapon.ReactionSkillObjs)
        {
            int id = counter;
            counter++;
            GameObject reactionSkillCard = Instantiate(skillCardPrefab, reactionsContainer);
            reactionSkillCard.GetComponent<SkillButton>().InitializeCardForReactions(pc, weapon, id);
        }
    }

    void OnEnable()
    {
        if (initialized && gameObject.activeSelf)
        {
            buttonGroupActions.Select(0);
        }
    }
}
