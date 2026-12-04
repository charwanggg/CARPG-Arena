using System.Collections;
using UnityEngine;

public class WeaponButtonsMenu : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Transform actionsContainer;
    [SerializeField] private Transform reactionsContainer;
    [SerializeField] private WeaponInfoCard weaponInfo;
    [SerializeField] private AmmoTracker ammoTracker;

    [Header("Prefabs")]
    [SerializeField] private GameObject basicAttackPrefab;
    [SerializeField] private GameObject skillCardPrefab;
    [SerializeField] private GameObject reactionCardPrefab;

    public SelectableButtonGroup actionsButtonGroup;
    private PlayerController pc;
    private IWeapon weapon;
    private bool initialized = false;
    public void Initialize(IWeapon w, PlayerController p, Hero hero)
    {
        pc = p;
        weapon = w;
        ammoTracker.Initialize(weapon, hero.ghost);
        InitializeActions(hero);
        InitializeReactions(hero);
        initialized = true;
        hero.OnTurnPrompt += OnEnable;
    }

    public void InitializeActions(Hero hero)
    {
        // GameObject winfoGameObject = Instantiate(weaponInfoPrefab, actionsContainer);
        // winfoGameObject.GetComponent<WeaponInfoCard>().InitializeCard(weapon);
        weaponInfo.InitializeCard(weapon);

        GameObject baInfoGameObject = Instantiate(basicAttackPrefab, actionsContainer);
        baInfoGameObject.GetComponent<BasicAttackButton>().InitializeCard(pc, hero, weapon);

        actionsButtonGroup.AddButton(baInfoGameObject.GetComponent<SelectableButton>());

        int i = 1;
        foreach (ISkillObj skillObj in weapon.SkillObjs)
        {
            GameObject skillInfoGameObject = Instantiate(skillCardPrefab, actionsContainer);
            SelectableButton selectableButton = skillInfoGameObject.GetComponent<SelectableButton>();
            actionsButtonGroup.AddButton(selectableButton);
            skillInfoGameObject.GetComponent<SkillButton>().InitializeCard(pc, hero, weapon, i);
            i++;
        }      
    }

    public void InitializeReactions(Hero hero)
    {
        GameObject blockInfo = Instantiate(reactionCardPrefab, reactionsContainer);
        string bN = ((int)(weapon.BlockNegation * 100)) + "%";
        blockInfo.GetComponent<ReactionButton>().InitializeCard(pc, hero, weapon, 0);

        // GameObject dodgeInfo = Instantiate(reactionCardPrefab, reactionsContainer);
        // dodgeInfo.GetComponent<ReactionButton>().InitializeCard(pc, hero, weapon, 1);
        
        GameObject parryInfo = Instantiate(reactionCardPrefab, reactionsContainer);
        parryInfo.GetComponent<ReactionButton>().InitializeCard(pc, hero, weapon, 2);

        int counter = 3;
        foreach (IReactionSkillObj skillObj in weapon.ReactionSkillObjs)
        {
            int id = counter;
            counter++;
            GameObject reactionSkillCard = Instantiate(skillCardPrefab, reactionsContainer);
            reactionSkillCard.GetComponent<SkillButton>().InitializeCardForReactions(pc, hero, weapon, id);
        }
    }

    void OnEnable()
    {
        if (initialized && gameObject.activeSelf)
        {
            StartCoroutine(WaitBeforeSelectingFirstButton(0.1f));
        }
    }

    void OnDisable()
    {
        if (initialized)
        {
            actionsButtonGroup.Select(null);
        }
    }

    public IEnumerator WaitBeforeSelectingFirstButton(float waitTime)
    {
        yield return new WaitForSeconds(waitTime);
        actionsButtonGroup.Select(0);
    }
}
