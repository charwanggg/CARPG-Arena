using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SingleWeaponLoadout : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
   
    [Header("Empty")]
    [SerializeField] private GameObject emptyObject;

    [Header("Bag Space Not Unlocked")]
    [SerializeField] private GameObject bagSpaceNotUnlockedObject;
    [SerializeField] private TextMeshProUGUI bagSpaceNotUnlockedReasonText;

    [Header("Weapon View")]
    [SerializeField] private GameObject removeButton;
    [SerializeField] private GameObject weaponViewContainer;
    [SerializeField] private WeaponInfoCard weaponInfoCard;
    [SerializeField] private TextMeshProUGUI column1Text;
    [SerializeField] private TextMeshProUGUI column2Text;
    [SerializeField] private TextMeshProUGUI skillHeaderText;
    [SerializeField] private TextMeshProUGUI spellHeaderText;
    [SerializeField] private Transform skillSocketContainer;
    [SerializeField] private Transform spellSocketContainer;
    [SerializeField] private GameObject skillSocketPrefab;
    [SerializeField] private GameObject skillSocketPrefabEmpty;
    private readonly List<GameObject> skillSockets = new();
    private WeaponLoadoutDisplay loadoutParent;

    private OwnedWeapon thisWeapon;
    private bool isHovered;

    private void OnEnable()
    {
        UpdateRemoveButton();
    }

    private void OnDisable()
    {
        isHovered = false;
        UpdateRemoveButton();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateRemoveButton();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        UpdateRemoveButton();
    }

    public void SetUpLoadoutDisplay(OwnedWeapon ownedWeapon, int startingHandsOn, WeaponLoadoutDisplay wld,
        ActorStats stats = null)
    {
        var catalog = GeneralInfoManager.Instance;
        if (ownedWeapon == null || catalog == null || catalog.WeaponRegistry == null ||
            !catalog.WeaponRegistry.TryGetPrefab(ownedWeapon.weaponID, out var weapon))
        {
            SetUpBagSpaceNotUnlocked("Weapon unavailable");
            return;
        }
        thisWeapon = ownedWeapon;
        loadoutParent = wld;
        
        SetView(weaponViewContainer, false);
        if (weaponInfoCard != null)
            weaponInfoCard.InitializeCard(weapon.WeaponInfo);

        UpdateWeaponStats(weapon, startingHandsOn, stats);
        UpdateSkillSockets(ownedWeapon, weapon, catalog.SkillRegistry);

        this.GetComponent<Button>().onClick.AddListener(() => loadoutParent.OpenWeaponDrawer());
    }

    public void SetUpEmpty()
    {
        thisWeapon = null;
        SetView(emptyObject, true);
        ClearSkillSockets();
        
    }

    public void SetUpBagSpaceNotUnlocked(string reason)
    {
        thisWeapon = null;
        bagSpaceNotUnlockedReasonText.text = reason;
        SetView(bagSpaceNotUnlockedObject, false);
        ClearSkillSockets();
    }

    private void SetView(GameObject visibleView, bool interactable)
    {
        if (emptyObject != null) emptyObject.SetActive(emptyObject == visibleView);
        if (bagSpaceNotUnlockedObject != null) bagSpaceNotUnlockedObject.SetActive(bagSpaceNotUnlockedObject == visibleView);
        if (weaponViewContainer != null) weaponViewContainer.SetActive(weaponViewContainer == visibleView);
        if (TryGetComponent<Button>(out var button)) button.interactable = interactable;
        UpdateRemoveButton();
    }

    private void UpdateRemoveButton()
    {
        if (removeButton != null)
            removeButton.SetActive(isHovered && thisWeapon != null);
    }

    private void UpdateWeaponStats(BasicWeapon weapon, int startingHandsOn, ActorStats stats)
    {
        var (attackDamage, attack, blockNegation) = weapon.GetHuskPreviewStats(stats, startingHandsOn);
        column1Text.text = $"{weapon.BD}\n {attackDamage}\n {attack}\n {weapon.xA}<sprite name=\"actionenergy\">";
        column2Text.text = $"{blockNegation:0.##%}\n {weapon.ParryReduction}\n {weapon.Range}";
    }

    private void UpdateSkillSockets(OwnedWeapon ownedWeapon, BasicWeapon weapon, SkillRegistry registry)
    {
        ClearSkillSockets();

        int skillCapacity = weapon.MaxSkillsKnown;
        int spellCapacity = weapon.SpellSlots;
        int skillCount = 0;
        int spellCount = 0;
        var weaponType = weapon.WeaponInfo.weaponType;

        spellHeaderText.gameObject.SetActive(spellCapacity > 0);
        spellSocketContainer.gameObject.SetActive(spellCapacity > 0);

        var socketSkillIDs = ownedWeapon.socketSkillIDs;
        int savedSocketCount = socketSkillIDs?.Count ?? 0;
        for (int i = 0; i < savedSocketCount; i++)
        {
            int skillID = socketSkillIDs[i];
            if (skillID < 0)
                continue;

            var skillPrefab = registry != null ? registry.GetBuildSkill(skillID, weaponType) : null;
            if (skillPrefab != null && skillPrefab.TryGetComponent<ISpellObj>(out _))
            {
                if (spellCount >= spellCapacity) continue;
                spellCount++;
                AddOccupiedSocket(spellSocketContainer, ownedWeapon, i, weaponType, registry);
            }
            else
            {
                if (skillCount >= skillCapacity) continue;
                skillCount++;
                AddOccupiedSocket(skillSocketContainer, ownedWeapon, i, weaponType, registry);
            }
        }
        
        if (skillCount < skillCapacity)
            AddEmptySocket(skillSocketContainer, ownedWeapon, spellSocket: false);

        if (spellCount < spellCapacity)
            AddEmptySocket(spellSocketContainer, ownedWeapon, spellSocket: true);

        skillHeaderText.text = $"Skills ({skillCount}/{skillCapacity})";
        spellHeaderText.text = $"Spells ({spellCount}/{spellCapacity})";
    }

    private void AddEmptySocket(Transform container, OwnedWeapon weapon, bool spellSocket)
    {
        GameObject socket = Instantiate(skillSocketPrefabEmpty, container);
        socket.GetComponent<Button>().onClick.AddListener(() => loadoutParent.OpenSkillOrbDrawer(weapon, spellSocket));
        skillSockets.Add(socket);
    }

    private void AddOccupiedSocket(Transform container, OwnedWeapon weapon, int socketIndex, WeaponType weaponType, SkillRegistry registry)
    {
        int skillID = weapon.socketSkillIDs[socketIndex];
        GameObject socket = Instantiate(skillSocketPrefab, container);
        socket.GetComponent<SkillEntry>().InitializeSkillEntry(skillID, weaponType, registry);

        Button removalButton = socket.GetComponentInChildren<Button>(includeInactive: true);
        if (removalButton != null)
            removalButton.onClick.AddListener(() => loadoutParent.OnRemoveSkillOrb(weapon.instanceID, socketIndex, skillID));

        skillSockets.Add(socket);
        socket.SetActive(true);
    }

    private void ClearSkillSockets()
    {
        foreach (GameObject socket in skillSockets)
        {
            // Destroy is deferred until the end of the frame.
            socket.SetActive(false);
            Destroy(socket);
        }

        skillSockets.Clear();
    }

    public void Unequip()
    {
        if (thisWeapon == null)
            return;

        SinglePlayerCampaignManager.Instance.Inventory.RemoveWeaponFromHuskOwner(thisWeapon.instanceID);
        loadoutParent.UpdateLoadoutDisplay(SinglePlayerCampaignManager.Instance.CurrSelectedHusk);
    }
}
