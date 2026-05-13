using UnityEngine;

public class WeaponCardContainer : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    
    private GameObject ActionCard;
    private GameObject ReactionCard;
    [SerializeField] private WeaponCard weaponCardPrefab;

    public void Initialize(IWeapon w, PlayerController pc)
    {
        WeaponCard ac = Instantiate(weaponCardPrefab, this.transform);
        ac.InitializeWeaponCard(pc, w);
        ActionCard = ac.gameObject;

        WeaponCard rc = Instantiate(weaponCardPrefab, this.transform);
        ReactionCard = rc.gameObject;
        rc.InitializeWeaponCardForReactions(pc, w);
        // weaponsInBag[weapon] = g;
        ActionCard.SetActive(true);
        ReactionCard.SetActive(false);

        pc.AssignedCharacter.OnReactionPrompt += (a) => {SwitchTo(1);};
        pc.AssignedCharacter.OnTurnPrompt += () => {SwitchTo(0);};
    }
    

    public void SwitchTo(int i)
    {
        ActionCard.SetActive(i == 0);
        ReactionCard.SetActive(i == 1);
    }

}
