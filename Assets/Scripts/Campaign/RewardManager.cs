using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using Random = UnityEngine.Random;

public class RewardManager : MonoBehaviour
{
    //Essential
    private const int maxTier = 4;
    private const string CrystalEssenceItemId = "0";
    private int currentTier = 1;
    private static readonly int[] NumRewardSetsByTier = { 3, 5, 7, 9 };
    private static readonly decimal[] CrystalEssenceTierMultipliers = { 1m, 1.2m, 1.4m, 1.6m };
    [SerializeField] private int UpgradeChances;
    private int rewardSetsRemaining;
    private int minimumRewardOptions = 1;
    private int maximumRewardOptions = 3;
    [SerializeField] private List<WeightedReward> rewardPool;
    [SerializeField] private WeaponRegistry weaponRegistry;
    [SerializeField] private SkillRegistry skillRegistry;


    [Header("Camera")]
    [SerializeField] private float camOpenAngle;
    [SerializeField] private AnimationCurve camLookUpCurve;
    [Header("Upgrade Effects")]
    [SerializeField] private Animator chestAnim;
    [SerializeField] private ParticleSystem flash;
    [SerializeField] private VFXWrapper upgradeVFX;
    [SerializeField] private VFXWrapper noupgradeVFX;
    [SerializeField] private VFXWrapper openVFX;
    [SerializeField, Min(0f)] private float upgradeVFXDelay = 0.25f;
    [SerializeField] private float noupgradeVFXDelay = 0.25f;
    [SerializeField] private Transform pipContainer;
    [SerializeField] private HandPip upgradePipPrefab;
    [SerializeField] private List<RewardSkyBoxColor> rewardSkyBoxColors;
    [SerializeField] private GameObject remainingRewardsContainer;
    [SerializeField] private TextMeshProUGUI remainingRewardsText;

    [Header("Rewards")]
    [SerializeField] private RewardOption rewardOption;
    [SerializeField] private CustomHorizontalLayout rewardLayout;
    [SerializeField, Min(0f)] private float rewardOpenDelay = 0.6f;
    
    private static readonly int TopColorId = Shader.PropertyToID("_TopColor");
    private static readonly int BottomColorId = Shader.PropertyToID("_BottomColor");
    private readonly List<HandPip> upgradeChancePips = new();
    private readonly List<RewardOption> activeRewardOptions = new();
    private Material originalSkyboxMaterial;
    private Material rewardSkyboxMaterial;
    private int currentSkyboxColorIndex;
    private Coroutine cameraLookUpCo;
    private Coroutine delayedUpgradeVFXCo;
    private Coroutine rewardSetCo;
    private VFXWrapper pendingUpgradeVFX;
    private bool isPendingSuccessfulUpgradeVFX;
    private bool isOpened;
    private bool isChangingRewardSet;

    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeSkybox();

        for (int i = 0; i < UpgradeChances; i++)
        {
            HandPip upgradeChancePip = Instantiate(upgradePipPrefab, pipContainer);
            upgradeChancePips.Add(upgradeChancePip);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (delayedUpgradeVFXCo != null)
            {
                // if (!isPendingSuccessfulUpgradeVFX)
                // {
                //     PlayPendingUpgradeVFX();
                // }
                return;
            }

            if (isOpened)
            {
                return;
            }

            if (UpgradeChances == 0 || currentTier == maxTier)
            {
                Open();
            }
            else
            {
                TryUpgrade();
            }

        }
    }

    public void TryUpgrade()
    {
        int rand = Random.Range(1, 4);
        UpgradeChances--;
        if (rand == 1)
        {
            chestAnim.SetTrigger("Upgrade");
            StartDelayedUpgradeVFX(upgradeVFX, upgradeVFXDelay, isUpgrade: true);
            flash.Play();
            ApplyNextSkyboxColor();
            currentTier = Mathf.Min(currentTier + 1, maxTier);
            if (currentTier == maxTier)
            {
                pipContainer.gameObject.SetActive(false);
            }
        }
        else
        {
            chestAnim.SetTrigger("Spin");
            StartDelayedUpgradeVFX(noupgradeVFX, noupgradeVFXDelay, isUpgrade: false);
            flash.Play();
        }

        upgradeChancePips[UpgradeChances].SetCharged(false);

    }

    private void StartDelayedUpgradeVFX(VFXWrapper vfx, float delay, bool isUpgrade)
    {
        if (delayedUpgradeVFXCo != null)
        {
            PlayPendingUpgradeVFX();
        }

        pendingUpgradeVFX = vfx;
        isPendingSuccessfulUpgradeVFX = isUpgrade;
        delayedUpgradeVFXCo = StartCoroutine(PlayUpgradeVFXAfterDelay(delay));
    }

    private IEnumerator PlayUpgradeVFXAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        VFXWrapper vfx = pendingUpgradeVFX;
        delayedUpgradeVFXCo = null;
        pendingUpgradeVFX = null;
        isPendingSuccessfulUpgradeVFX = false;
        vfx?.Play();
        yield return new WaitForSeconds(0.1f);
    }

    private void PlayPendingUpgradeVFX()
    {
        if (delayedUpgradeVFXCo != null)
        {
            StopCoroutine(delayedUpgradeVFXCo);
        }

        VFXWrapper vfx = pendingUpgradeVFX;
        delayedUpgradeVFXCo = null;
        pendingUpgradeVFX = null;
        isPendingSuccessfulUpgradeVFX = false;
        vfx?.Play();
    }

    private void InitializeSkybox()
    {
        if (RenderSettings.skybox == null || rewardSkyBoxColors == null || rewardSkyBoxColors.Count == 0)
        {
            return;
        }

        originalSkyboxMaterial = RenderSettings.skybox;
        rewardSkyboxMaterial = Instantiate(originalSkyboxMaterial);
        RenderSettings.skybox = rewardSkyboxMaterial;
        currentSkyboxColorIndex = 0;
        ApplySkyboxColor(rewardSkyBoxColors[currentSkyboxColorIndex]);
    }

    private Coroutine skyBoxColorCo;
    private void ApplyNextSkyboxColor()
    {
        if (rewardSkyboxMaterial == null || currentSkyboxColorIndex >= rewardSkyBoxColors.Count - 1)
        {
            return;
        }

        if (skyBoxColorCo != null)
        {
            StopCoroutine(skyBoxColorCo);
            ApplySkyboxColor(rewardSkyBoxColors[currentSkyboxColorIndex]);
        }
        currentSkyboxColorIndex++;
        skyBoxColorCo = StartCoroutine(WaitBeforeApplyNextSkyBoxColor());
    }
    private IEnumerator WaitBeforeApplyNextSkyBoxColor()
    {
        yield return new WaitForSeconds(0.3f); 
        ApplySkyboxColor(rewardSkyBoxColors[currentSkyboxColorIndex]);
        skyBoxColorCo = null;
    }

    private void ApplySkyboxColor(RewardSkyBoxColor skyboxColor)
    {
        bool colorChanged = false;

        if (rewardSkyboxMaterial.HasProperty(TopColorId))
        {
            rewardSkyboxMaterial.SetColor(TopColorId, skyboxColor.top);
            colorChanged = true;
        }

        if (rewardSkyboxMaterial.HasProperty(BottomColorId))
        {
            rewardSkyboxMaterial.SetColor(BottomColorId, skyboxColor.bottom);
            colorChanged = true;
        }

        if (colorChanged)
        {
            DynamicGI.UpdateEnvironment();
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromRewardOptions();

        if (RenderSettings.skybox == rewardSkyboxMaterial)
        {
            RenderSettings.skybox = originalSkyboxMaterial;
        }

        if (rewardSkyboxMaterial != null)
        {
            Destroy(rewardSkyboxMaterial);
        }
    }

    public void Open()
    {
        if (isOpened)
        {
            return;
        }

        chestAnim.SetTrigger("Open");
        openVFX.Play();

        if (cameraLookUpCo != null)
        {
            StopCoroutine(cameraLookUpCo);
        }

        cameraLookUpCo = StartCoroutine(LookUpCamera());
        rewardSetCo = StartCoroutine(OpenFirstRewardSet());
        pipContainer.gameObject.SetActive(false);

        rewardSetsRemaining = NumRewardSetsByTier[currentTier - 1];
        remainingRewardsText.text = rewardSetsRemaining + "";
        isOpened = true;
    }

    private IEnumerator OpenFirstRewardSet()
    {
        yield return new WaitForSeconds(rewardOpenDelay + 0.5f);
        rewardSetCo = null;
        remainingRewardsContainer.SetActive(true);

        var campaign = SinglePlayerCampaignManager.Instance;
        ItemDefinition crystalEssence = campaign.GetItemDefinition(CrystalEssenceItemId);
        if (crystalEssence == null)
        {
            Debug.LogError("Crystal Essence is missing from the campaign item registry.", this);
            InstantiateNextItemSet();
            yield break;
        }

        decimal baseAmount = (70 + 50m * campaign.CurrentLevel) * CrystalEssenceTierMultipliers[currentTier - 1];
        int minimum = (int)decimal.Ceiling(baseAmount * 0.75m);
        int maximum = (int)decimal.Floor(baseAmount * 1.25m);

        RewardOption option = Instantiate(rewardOption, rewardLayout.transform);
        option.InitializeItem(crystalEssence, Random.Range(minimum, maximum + 1));
        RegisterRewardOption(option);
        yield return RevealRewardOptions();
    }

    private IEnumerator LookUpCamera()
    {
        yield return new WaitForSeconds(0.3f);
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            cameraLookUpCo = null;
            yield break;
        }

        Transform cameraTransform = mainCamera.transform;
        Quaternion startAngles = cameraTransform.rotation;
        Vector3 angles = cameraTransform.rotation.eulerAngles;
        angles.x = camOpenAngle;
        Quaternion endAngles = Quaternion.Euler(angles);

        float duration = 0.7f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed/duration;
            t = camLookUpCurve.Evaluate(t);

            cameraTransform.rotation = Quaternion.Slerp(startAngles, endAngles, t);
            yield return null;
        }

        startAngles.x = camOpenAngle;
        cameraTransform.rotation = endAngles;
        cameraLookUpCo = null;
    }

    public void InstantiateNextItemSet()
    {
        if (rewardSetsRemaining <= 0)
        {
            Debug.Log("DONE, go back");
            SceneTransitionManager.Instance.TransitionToScene("Rest Scene");
            return;
        }
        if (isChangingRewardSet || activeRewardOptions.Count > 0)
        {
            return;
        }

        List<WeaponData> availableWeapons = new();
        if (weaponRegistry != null)
        {
            foreach (WeaponData weapon in weaponRegistry.Weapons)
            {
                if (weapon != null) availableWeapons.Add(weapon);
            }
        }

        List<SkillData> availableSkills = new();
        if (skillRegistry != null)
        {
            foreach (SkillData skill in skillRegistry.SkillData)
            {
                if (skill != null) availableSkills.Add(skill);
            }
        }

        List<WeightedReward> availableRewards = new();
        if (rewardPool != null)
        {
            foreach (WeightedReward reward in rewardPool)
            {
                bool hasSource = reward.rewardType switch
                {
                    RewardType.Item => reward.item != null && reward.HasValidQuantity,
                    RewardType.Weapon => availableWeapons.Count > 0,
                    RewardType.SkillOrb => availableSkills.Count > 0,
                    _ => false,
                };
                if (hasSource && reward.weight > 0f && !float.IsInfinity(reward.weight))
                {
                    availableRewards.Add(reward);
                }
            }
        }

        if (availableRewards.Count == 0)
        {
            Debug.LogError("RewardManager has no valid weighted rewards to draw.", this);
            return;
        }

        int optionCount = Mathf.Min(
            Random.Range(minimumRewardOptions, maximumRewardOptions + 1),
            availableRewards.Count);
        rewardSetsRemaining--;
        remainingRewardsText.text = rewardSetsRemaining + "";

        StartCoroutine(InstantiateRewardSetCor(optionCount, availableRewards, availableWeapons, availableSkills));
    }

    private static WeightedReward DrawReward(List<WeightedReward> availableRewards)
    {
        double totalWeight = 0d;
        foreach (WeightedReward reward in availableRewards)
        {
            totalWeight += reward.weight;
        }

        double roll = Random.value * totalWeight;
        for (int i = 0; i < availableRewards.Count; i++)
        {
            roll -= availableRewards[i].weight;
            if (roll < 0d || i == availableRewards.Count - 1)
            {
                WeightedReward selected = availableRewards[i];
                availableRewards.RemoveAt(i);
                return selected;
            }
        }

        // The loop always returns for a nonempty list.
        throw new System.InvalidOperationException("Cannot draw from an empty reward pool.");
    }

    private IEnumerator InstantiateRewardSetCor(int optionCount, List<WeightedReward> availableRewards,
        List<WeaponData> availableWeapons, List<SkillData> availableSkills)
    {
        for (int i = 0; i < optionCount; i++)
        {
            WeightedReward drawnReward = DrawReward(availableRewards);
            RewardOption option = Instantiate(rewardOption, rewardLayout.transform);
            switch (drawnReward.rewardType)
            {
                case RewardType.Item:
                    option.InitializeItem(drawnReward.item, drawnReward.RollQuantity());
                    break;
                case RewardType.Weapon:
                    option.InitializeWeapon(availableWeapons[Random.Range(0, availableWeapons.Count)]);
                    break;
                case RewardType.SkillOrb:
                    option.InitializeSkillOrb(availableSkills[Random.Range(0, availableSkills.Count)]);
                    break;
            }
            RegisterRewardOption(option);
        }

        yield return RevealRewardOptions();
    }

    private void RegisterRewardOption(RewardOption option)
    {
        rewardLayout.Add(option.gameObject);
        option.gameObject.SetActive(false);
        option.OnChosen += HandleRewardChosen;
        activeRewardOptions.Add(option);
    }

    private IEnumerator RevealRewardOptions()
    {
        foreach (RewardOption opt in activeRewardOptions)
        {
            opt.SetOpenPositionFromCurrentLayout();
            opt.Open();
            yield return new WaitForSeconds(0.1f);
        }
    }

    private void HandleRewardChosen(RewardOption chosenOption)
    {
        if (isChangingRewardSet || !activeRewardOptions.Contains(chosenOption))
        {
            return;
        }

        rewardLayout.ClearList();

        isChangingRewardSet = true;
        float closeDuration = chosenOption.CloseDuration;

        switch(chosenOption.SelectedRewardType)
        {
            case RewardType.Item: 
                SinglePlayerCampaignManager.Instance.Inventory.Add(chosenOption.Item.ID, chosenOption.Quantity);
                break;

            case RewardType.Weapon:
                SinglePlayerCampaignManager.Instance.Inventory.GiveWeapon(chosenOption.Weapon.id);
                break;
            
            case RewardType.SkillOrb:
                SinglePlayerCampaignManager.Instance.Inventory.AddSkillOrb(chosenOption.SkillOrb.SkillID);
                break;
            
        }

        foreach (RewardOption option in activeRewardOptions)
        {
            option.SetInteractable(false);
            option.OnChosen -= HandleRewardChosen;
            closeDuration = Mathf.Max(closeDuration, option.CloseDuration);

            if (option != chosenOption)
            {
                option.Close();
            }
        }

        rewardSetCo = StartCoroutine(ReplaceRewardSetAfterDelay(closeDuration));
    }

    private IEnumerator ReplaceRewardSetAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        yield return null;

        foreach (RewardOption option in activeRewardOptions)
        {
            if (option != null)
            {
                Destroy(option.gameObject);
            }
        }

        activeRewardOptions.Clear();
        isChangingRewardSet = false;
        rewardSetCo = null;
        InstantiateNextItemSet();
    }

    private void UnsubscribeFromRewardOptions()
    {
        foreach (RewardOption option in activeRewardOptions)
        {
            if (option != null)
            {
                option.OnChosen -= HandleRewardChosen;
            }
        }
    }
}


[System.Serializable]
public struct RewardSkyBoxColor
{
    public Color top;
    public Color bottom;
}


public enum RewardQuantityMode
{
    Constant,
    RandomRange,
}

public enum RewardType { Item, Weapon, SkillOrb }

[System.Serializable]
public struct WeightedReward
{
    public RewardType rewardType;
    public ItemDefinition item;
    public RewardQuantityMode quantityMode;
    public int quantity;
    public int minQuantity;
    public int maxQuantity;
    public float weight;

    public bool HasValidQuantity => quantityMode switch
    {
        RewardQuantityMode.Constant => quantity > 0,
        RewardQuantityMode.RandomRange => minQuantity > 0 && maxQuantity >= minQuantity,
        _ => false,
    };

    public int RollQuantity()
    {
        if (quantityMode == RewardQuantityMode.Constant)
        {
            return quantity;
        }

        // Random.Range's integer upper bound is exclusive. Shift the interval
        // down when the maximum is int.MaxValue to keep both ends reachable.
        return maxQuantity == int.MaxValue
            ? Random.Range(minQuantity - 1, maxQuantity) + 1
            : Random.Range(minQuantity, maxQuantity + 1);
    }
}
