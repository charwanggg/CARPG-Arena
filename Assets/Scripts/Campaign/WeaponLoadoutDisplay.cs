using UnityEngine;
using UnityEngine.UI;

public class WeaponLoadoutDisplay : MonoBehaviour
{
    private const int MaxBagSlots = 2;
    [SerializeField] private SingleWeaponLoadout[] slots;
    private SinglePlayerCampaignManager campaign;
    [SerializeField] private GameObject weaponDrawer;
    [SerializeField] private Transform weaponDrawerContainer;
    [SerializeField] private GameObject weaponDrawerSlotPrefab;
    [SerializeField] private GameObject skillOrbDrawer;
    [SerializeField] private GameObject skillDrawerSlotPrefab;
    [SerializeField] private CanvasToggler drawerToggler;

    private bool started;

    private void OnEnable()
    {
        if (started)
            BindCampaign();

        UpdateLoadoutDisplay(SinglePlayerCampaignManager.Instance.CurrSelectedHusk);
    }

    private void Start()
    {
        // Let the campaign manager and weapon catalog initialize before drawing the loadout.
        started = true;
        BindCampaign();
    }

    private void OnDisable()
    {
        if (campaign != null)
        {
            campaign.OnHuskChange -= UpdateLoadoutDisplay;
            campaign.OnHuskStatChange -= RefreshSelectedHusk;
        }

        campaign = null;
    }

    public void OnSelectWeapon(string instanceID)
    {
        
        CampaignHusk curr = SinglePlayerCampaignManager.Instance.CurrSelectedHusk;
        SinglePlayerCampaignManager.Instance.Inventory.GiveHuskWeapon(
            curr.instanceID,
            instanceID
        );
        UpdateLoadoutDisplay(curr);
        drawerToggler.Hide();
    }

    private void OnSelectSkillOrb(string weaponInstanceID, int skillID)
    {
        var manager = SinglePlayerCampaignManager.Instance;
        var husk = manager?.CurrSelectedHusk;
        var inventory = manager?.Inventory;
        if (husk == null || inventory == null || inventory.FindCarrier(weaponInstanceID) != husk ||
            !inventory.AttachSkillOrb(weaponInstanceID, skillID))
            return;

        UpdateLoadoutDisplay(husk);
        CloseSkillOrbDrawer();
    }

    internal void OnRemoveSkillOrb(string weaponInstanceID, int socketIndex, int skillID)
    {
        var manager = SinglePlayerCampaignManager.Instance;
        var husk = manager?.CurrSelectedHusk;
        var inventory = manager?.Inventory;
        if (husk == null || inventory == null || inventory.FindCarrier(weaponInstanceID) != husk ||
            !inventory.DetachSkillOrb(weaponInstanceID, socketIndex, skillID))
            return;

        UpdateLoadoutDisplay(husk);
        CloseSkillOrbDrawer();
    }

    public void OpenWeaponDrawer()
    {
        UpdateWeaponDrawer(SinglePlayerCampaignManager.Instance?.Inventory);
        drawerToggler.ToggleTo(0);
    }

    public void CloseWeaponDrawer()
    {
        drawerToggler.Hide();
    }

    public void OpenSkillOrbDrawer(OwnedWeapon weapon, bool spellSocket)
    {
        UpdateSkillDrawer(SinglePlayerCampaignManager.Instance?.Inventory, weapon, spellSocket);
        drawerToggler.ToggleTo(1);
    }

    public void CloseSkillOrbDrawer()
    {
        drawerToggler.Hide();
    }
    public void UpdateWeaponDrawer(PlayerInventory inventory)
    {
        if (weaponDrawerContainer == null || weaponDrawerSlotPrefab == null)
            return;

        ClearDrawer(weaponDrawerContainer);
        var registry = GeneralInfoManager.Instance?.WeaponRegistry;
        if (inventory == null || registry == null)
            return;

        foreach (OwnedWeapon weapon in inventory.GetLooseWeapons())
        {
            GameObject g = Instantiate(weaponDrawerSlotPrefab, weaponDrawerContainer);
            if (registry.TryGet(weapon.weaponID, out var data))
            {
                g.GetComponent<WeaponInfoCard>().InitializeCard(data);
            }
            g.GetComponent<ClassicButton>().OnClickEvent.AddListener(() => OnSelectWeapon(weapon.instanceID));                
        }
    }

    private void UpdateSkillDrawer(PlayerInventory inventory, OwnedWeapon weapon, bool spellSocket)
    {
        if (skillOrbDrawer == null || skillDrawerSlotPrefab == null)
            return;

        var container = skillOrbDrawer.transform;
        ClearDrawer(container);
        var catalog = GeneralInfoManager.Instance;
        var registry = catalog?.SkillRegistry;
        if (inventory == null || weapon == null || registry == null || catalog.WeaponRegistry == null ||
            !catalog.WeaponRegistry.TryGetPrefab(weapon.weaponID, out var weaponPrefab))
            return;

        var weaponType = weaponPrefab.WeaponInfo.weaponType;
        foreach (SkillOrbStack stack in inventory.LooseOrbs)
        {
            if (stack == null || stack.quantity <= 0 || stack.skillID < 0)
                continue;

            int buildID = registry.ResolveSkillOrbBuildID(stack.skillID);
            var data = registry.GetBuildSkillData(buildID, weaponType);
            if (data == null)
                continue;

            var skillPrefab = registry.GetBuildSkill(buildID, weaponType);
            if (skillPrefab == null || skillPrefab.TryGetComponent<ISpellObj>(out _) != spellSocket ||
                !PlayerInventory.TryBuildWithSkillOrb(weapon, buildID, weaponPrefab, registry, out _))
                continue;

            for (int i = 0; i < stack.quantity; i++)
            {
                GameObject g = Instantiate(skillDrawerSlotPrefab, container);
                g.GetComponent<SkillEntry>().InitializeSkillEntry(data);
                g.GetComponent<Button>().onClick.AddListener(() => OnSelectSkillOrb(weapon.instanceID, stack.skillID));
            }
                
        }
    }

    private static void ClearDrawer(Transform container)
    {
        foreach (Transform child in container)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }
    }

    public void UpdateLoadoutDisplay(CampaignHusk husk)
    {
        if (husk == null)
        {
            foreach (var slot in slots)
                if (slot != null) slot.gameObject.SetActive(false);
            return;
        }

        var stats = husk.stats;
        int unlockedSlots = Hero.HandCount + stats.HeroBagSize;
        var weapons = husk.CarriedWeapons;
        for (int i = 0; i < slots.Length; i++)
        {

            var slot = slots[i];
            if (i >= unlockedSlots)
                slot.SetUpBagSpaceNotUnlocked(GetUnlockReason(stats, i - Hero.HandCount));
            else if (i >= weapons.Count)
            {
                slot.SetUpEmpty();
                var button = slot.GetComponent<Button>();
                button.onClick.RemoveListener(OpenWeaponDrawer);
                button.onClick.AddListener(OpenWeaponDrawer);
            }
            else
            {
                var carried = weapons[i];
                slot.SetUpLoadoutDisplay(carried.weapon, carried.startingHandsOn, this, stats);
            }

            slot.gameObject.SetActive(true);
        }
    }

    private void BindCampaign()
    {
        if (campaign != null || SinglePlayerCampaignManager.Instance == null)
            return;

        campaign = SinglePlayerCampaignManager.Instance;
        campaign.OnHuskChange += UpdateLoadoutDisplay;
        campaign.OnHuskStatChange += RefreshSelectedHusk;
        UpdateLoadoutDisplay(campaign.CurrSelectedHusk);
        UpdateWeaponDrawer(campaign.Inventory);
   }

    private void RefreshSelectedHusk(CampaignHusk husk)
    {
        if (husk == campaign.CurrSelectedHusk)
            UpdateLoadoutDisplay(husk);
    }

    private static string GetUnlockReason(ActorStats stats, int bagSlotIndex)
    {
        const string levelRequirement = "Unlocks at Level 20";
        const string enduranceRequirement = "Unlocks with 15 END";

        if (stats.Level >= 20) return enduranceRequirement;
        if (stats.END >= 15) return levelRequirement;

        return bagSlotIndex == 0 ? levelRequirement : enduranceRequirement;
    }
}
