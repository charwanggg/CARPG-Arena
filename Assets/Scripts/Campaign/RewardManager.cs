using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class RewardManager : MonoBehaviour
{
    //Essential
    private const int maxTier = 4;
    private int currentTier = 1;
    private static readonly int[] NumRewardSetsByTier = { 6, 8, 10, 12 };
    [SerializeField] private int UpgradeChances;
    private int rewardSetsRemaining;
    private int minimumRewardOptions = 1;
    private int maximumRewardOptions = 3;


    [Header("Camera")]
    [SerializeField] private float camOpenAngle;
    [SerializeField] private AnimationCurve camLookUpCurve;
    [Header("Upgrade Effects")]
    [SerializeField] private Animator chestAnim;
    [SerializeField] private VFXWrapper upgradeVFX;
    [SerializeField] private VFXWrapper noupgradeVFX;
    [SerializeField] private VFXWrapper openVFX;
    [SerializeField, Min(0f)] private float upgradeVFXDelay = 0.25f;
    [SerializeField] private Transform pipContainer;
    [SerializeField] private HandPip upgradePipPrefab;
    [SerializeField] private List<RewardSkyBoxColor> rewardSkyBoxColors;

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
                PlayPendingUpgradeVFX();
                return;
            }

            if (isOpened)
            {
                return;
            }
            if (UpgradeChances > 0)
            {
                TryUpgrade();
            }
            else
            {
                Open();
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
            StartDelayedUpgradeVFX(upgradeVFX);
            ApplyNextSkyboxColor();
            currentTier++;
        }
        else
        {
            chestAnim.SetTrigger("Spin");
            StartDelayedUpgradeVFX(noupgradeVFX);
        }

        upgradeChancePips[UpgradeChances].SetCharged(false);

    }

    private void StartDelayedUpgradeVFX(VFXWrapper vfx)
    {
        if (delayedUpgradeVFXCo != null)
        {
            PlayPendingUpgradeVFX();
        }

        pendingUpgradeVFX = vfx;
        delayedUpgradeVFXCo = StartCoroutine(PlayUpgradeVFXAfterDelay());
    }

    private IEnumerator PlayUpgradeVFXAfterDelay()
    {
        yield return new WaitForSeconds(upgradeVFXDelay);

        VFXWrapper vfx = pendingUpgradeVFX;
        delayedUpgradeVFXCo = null;
        pendingUpgradeVFX = null;
        vfx?.Play();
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
        isOpened = true;
    }

    private IEnumerator OpenFirstRewardSet()
    {
        yield return new WaitForSeconds(rewardOpenDelay + 0.5f);
        rewardSetCo = null;
        InstantiateNextItemSet();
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
            return;
        }
        if (isChangingRewardSet || activeRewardOptions.Count > 0)
        {
            return;
        }
        rewardSetsRemaining--;

        int optionCount = Random.Range(minimumRewardOptions, maximumRewardOptions + 1);

        StartCoroutine(InstantiateRewardSetCor(optionCount));
    }

    private IEnumerator InstantiateRewardSetCor(int optionCount)
    {
        for (int i = 0; i < optionCount; i++)
        {
            RewardOption option = Instantiate(rewardOption, rewardLayout.transform);
            rewardLayout.Add(option.gameObject);     
            option.gameObject.SetActive(false);       
    
            option.OnChosen += HandleRewardChosen;
            activeRewardOptions.Add(option);
        }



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
