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


    private List<UnderlineSelectButton> underlineSelectButtons;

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
            SetActiveButton(underlineSelectButtons[0]);
            underlineSelectButtons[0].OnClickEvent.Invoke();
        }
    }
    public void InitializeWeaponCard(PlayerController pc, IWeapon weapon)
    {
        initialized = true;
        GameObject winfoGameObject = Instantiate(weaponInfoPrefab, container);
        winfoGameObject.GetComponent<WeaponInfoCard>().InitializeCard(weapon);

        GameObject baInfoGameObject = Instantiate(basicAttackPrefab, container);
        baInfoGameObject.GetComponent<BasicAttackCard>().InitializeCard(pc, weapon, this);

        underlineSelectButtons = new List< UnderlineSelectButton>();
        underlineSelectButtons.Add(baInfoGameObject.GetComponent<UnderlineSelectButton>());
        
        int i = 1;
        foreach (ISkillObj skillObj in weapon.SkillObjs)
        {
            GameObject skillInfoGameObject = Instantiate(skillCardPrefab, container);
            skillInfoGameObject.GetComponent<SkillCard>().InitializeCard(pc, weapon, this, i);
            underlineSelectButtons.Add(skillInfoGameObject.GetComponent<UnderlineSelectButton>());
            i++;
        }        
    }

    public void InitializeWeaponCardForReactions(PlayerController pc, IWeapon weapon, int weaponID)
    {
        GameObject winfoGameObject = Instantiate(weaponInfoPrefab, container);
        winfoGameObject.GetComponent<WeaponInfoCard>().InitializeCard(weapon);

        GameObject blockInfo = Instantiate(reactionCardPrefab, container);
        string bN = ((int)(weapon.BlockNegation * 100)) + "%";
        blockInfo.GetComponent<ReactionCard>().InitializeCard(pc, weapon, "Block", 10 * weaponID, bN, 1);

        GameObject dodgeInfo = Instantiate(reactionCardPrefab, container);
        dodgeInfo.GetComponent<ReactionCard>().InitializeCard(pc, weapon, "Dodge", 10 * weaponID + 1, "" ,  3);
        
        GameObject parryInfo = Instantiate(reactionCardPrefab, container);
        parryInfo.GetComponent<ReactionCard>().InitializeCard(pc, weapon, "Parry", 10 * weaponID + 2, weapon.ParryNegation.ToString("P0"), 0);

        int counter = 3;
        foreach (IReactionSkillObj skillObj in weapon.ReactionSkillObjs)
        {
            int id = 10 * weaponID + counter;
            counter++;
            GameObject reactionSkillCard = Instantiate(skillCardPrefab, container);
            reactionSkillCard.GetComponent<SkillCard>().InitializeCardForReactions(pc, id);
        }
    }
    

    public void SetActiveButton(UnderlineSelectButton un)
    {
        foreach (UnderlineSelectButton b in underlineSelectButtons)
        {
            if (b != un)
            {
                b.selected = false;
            } else
            {
                b.selected = true;
            }
        }
    }

}
