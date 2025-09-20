using UnityEngine;

public class WeaponCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private GameObject weaponInfoPrefab;
    [SerializeField] private GameObject basicAttackPrefab;
    [SerializeField] private GameObject skillCardPrefab;
    [SerializeField] private Transform container;


    private PlayerController pc;
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
    public void InitializeWeaponCard(PlayerController pc, IWeapon weapon, int weaponID)
    {
        GameObject winfoGameObject = Instantiate(weaponInfoPrefab, container);
        winfoGameObject.GetComponent<WeaponInfoCard>().InitializeCard(weapon);

        GameObject baInfoGameObject = Instantiate(basicAttackPrefab, container);
        baInfoGameObject.GetComponent<BasicAttackCard>().InitializeCard(pc, weapon, weaponID);

        int counter = 1;
        foreach (ISkillObj skillObj in weapon.GetSkillObjects())
        {
            GameObject skillInfoGameObject = Instantiate(skillCardPrefab, container);
            int id = 10 * weaponID + counter;
            counter++;
            skillInfoGameObject.GetComponent<SkillCard>().InitializeCard(pc, id);
        }
    }

    public void InitializeWeaponCardForReactions(PlayerController pc, IWeapon weapon, int weaponID)
    {
        GameObject winfoGameObject = Instantiate(weaponInfoPrefab, container);
        winfoGameObject.GetComponent<WeaponInfoCard>().InitializeCard(weapon);
        foreach (ISkillObj skillObj in weapon.GetSkillObjects())
        {
            
        }
    }
    

}
