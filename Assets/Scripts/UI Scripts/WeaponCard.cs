using System.Collections.Generic;
using UnityEngine;

public class WeaponCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject weaponInfoPrefab;
    [SerializeField] private GameObject basicAttackPrefab;
    [SerializeField] private GameObject skillCardPrefab;
    [SerializeField] private GameObject reactionCardPrefab;
    [SerializeField] private Transform container;
    [SerializeField] private SlidingCanvas slidingCanvas;

    public SelectableButtonGroup buttonGroupActions;
    private PlayerController pc;
    private bool initialized = false;
    void Start()
    {
        
    }

    // Update is called once per frame
    private bool activeBefore;
    void Update()
    {
    }

    void OnEnable()
    {
        if (initialized)
        {
            buttonGroupActions.Select(0);
        }
    }
    public void InitializeWeaponCard(PlayerController pc, IWeapon weapon)
    {
        initialized = true;
        GameObject winfoGameObject = Instantiate(weaponInfoPrefab, container);
        winfoGameObject.GetComponent<WeaponInfoCard>().InitializeCard(weapon);

        GameObject baInfoGameObject = Instantiate(basicAttackPrefab, container);
        baInfoGameObject.GetComponent<BasicAttackCard>().InitializeCard(pc, weapon, this);

        buttonGroupActions.AddButton(baInfoGameObject.GetComponent<SelectableButton>());

        int i = 1;
        foreach (ISkillObj skillObj in weapon.SkillObjs)
        {
            GameObject skillInfoGameObject = Instantiate(skillCardPrefab, container);
            SelectableButton selectableButton = skillInfoGameObject.GetComponent<SelectableButton>();
            buttonGroupActions.AddButton(selectableButton);
            skillInfoGameObject.GetComponent<SkillCard>().InitializeCard(pc, weapon, this, i);
            i++;
        }        
    }

    public void InitializeWeaponCardForReactions(PlayerController pc, IWeapon weapon)
    {
        GameObject winfoGameObject = Instantiate(weaponInfoPrefab, container);
        winfoGameObject.GetComponent<WeaponInfoCard>().InitializeCard(weapon);

        GameObject blockInfo = Instantiate(reactionCardPrefab, container);
        string bN = ((int)(weapon.BlockNegation * 100)) + "%";
        blockInfo.GetComponent<ReactionCard>().InitializeCard(pc, weapon, 0);

        GameObject dodgeInfo = Instantiate(reactionCardPrefab, container);
        dodgeInfo.GetComponent<ReactionCard>().InitializeCard(pc, weapon, 1);
        
        GameObject parryInfo = Instantiate(reactionCardPrefab, container);
        parryInfo.GetComponent<ReactionCard>().InitializeCard(pc, weapon, 2);

        int counter = 3;
        foreach (IReactionSkillObj skillObj in weapon.ReactionSkillObjs)
        {
            int id = counter;
            counter++;
            GameObject reactionSkillCard = Instantiate(skillCardPrefab, container);
            reactionSkillCard.GetComponent<SkillCard>().InitializeCardForReactions(pc, weapon, id);
        }
    }
}
