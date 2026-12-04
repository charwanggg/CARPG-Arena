using UnityEngine;

public class RestingHusk : MonoBehaviour
{

    public GameObject[] restingHuskHeroes;
    [SerializeField] private AnimationClip restingIdleAnimation;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        var husks = SinglePlayerCampaignManager.Instance.Inventory.OwnedHusks;
        var actorData = GeneralInfoManager.Instance?.DefaultHuskActorData;
        for (int i = 0; i < restingHuskHeroes.Length; i++)
        {
            if (i >= husks.Count)
            {
                restingHuskHeroes[i].SetActive(false);
                continue;
            }

            restingHuskHeroes[i].SetActive(true);
            var animator = restingHuskHeroes[i].GetComponentInChildren<RiggedMiniAnimator>();
            Material skin = actorData == null ? null : actorData.GetSkin(husks[i].skinID);
            if (skin != null)
                animator.SetMaterial(skin);
            animator.SetIdle(restingIdleAnimation);
        }
    }

    public CampaignHusk GetHuskByGameObject(GameObject huskGO)
    {
        for (int i = 0; i < restingHuskHeroes.Length; i++)
        {
            if (restingHuskHeroes[i] == huskGO)
            {
                var husks = SinglePlayerCampaignManager.Instance.Inventory.OwnedHusks;
                if (i < husks.Count)
                    return husks[i];
            }
        }
        return null;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    
}
