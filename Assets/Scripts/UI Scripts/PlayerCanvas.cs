using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using Unity.VisualScripting;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.UI;

public class PlayerCanvas : MonoBehaviour
{
    private DuelManager dm;
    [Header("References")]
    public Canvas MainCanvas;
    private PlayerController pc;
    public HoverInfoBox HoverInfoBox;
    [SerializeField] private Camera uiCamera;
    [SerializeField] private Camera mainCamera;
    [SerializeField] public ReactionCanvas ReactionCanvas;
    [SerializeField] private RectTransform maincanvas;
    [SerializeField] private ProfilePicture profilePicture;
    [SerializeField] private EndScreen endScreen;
    public Dictionary<Hero, HeroSpecificUI> HeroToUI;
    [SerializeField] private HeroSpecificUI heroSpecificUIPrefab;
    public HeroSpecificUI HeroSpecificUI => HeroToUI[pc.AssignedCharacter];
    public Camera UICamera => uiCamera;
    [SerializeField] private SwapButton swapButton;

    [Header("World Space Stuff")]
    [SerializeField] private WorldSpaceHealthBar HealthBar;
    [SerializeField] private Transform WorldSpaceHealthBarContainer;
    [SerializeField] private DamagePopUp damagePopUp;
    [SerializeField] private StatusPopUp statusPopUp;
    [SerializeField] private StatusPopUp actionCountChangePopUp;
    [SerializeField] private Transform WorldPopUpContainer;

    [Header("Action Order")]
    [SerializeField] private ActionOrder actionOrder;

    [Header("Other Stuff")]
    [SerializeField] private TotalDamageTally totalDamageTally;
    [SerializeField] public BannerElement roundBanner;
    [SerializeField] private PlayerAlerts playerAlerts;
    [SerializeField] private ActionReactionWaitDisplay actionReactionWaitDisplay;

    //Private
    private Actor highlighted;
    private Dictionary<Actor, WorldSpaceHealthBar> ActorHealthBar;
    private Coroutine heroSpecificUIFadeCoroutine;

    private const float HeroSpecificUIFadeDuration = 0.15f;

    public void InitializeCanvas(PlayerController p, List<Hero> heroes)
    {
        pc = p;
        ReactionCanvas.Initialize(pc);
        profilePicture.Initialize(pc);

        dm = DuelManager.Instance;

        HeroToUI = new Dictionary<Hero, HeroSpecificUI>();

        foreach (Hero h in heroes)
        {
            HeroSpecificUI hspui = Instantiate(heroSpecificUIPrefab, transform);
            HeroToUI[h] = hspui;
            hspui.Initialize(pc, h, this);

            CanvasGroup canvasGroup = hspui.GetComponent<CanvasGroup>();
            bool isInitiallySelected = ReferenceEquals(h, pc.AssignedCharacter);
            canvasGroup.alpha = isInitiallySelected ? 1f : 0f;
            canvasGroup.interactable = isInitiallySelected;
            canvasGroup.blocksRaycasts = isInitiallySelected;
            hspui.gameObject.SetActive(isInitiallySelected);
        }
        

        ActorHealthBar = new Dictionary<Actor, WorldSpaceHealthBar>();

        List<Actor> actorList = dm.ActiveActorsList();
        for (int i = 0; i < actorList.Count; i++)
        {
            WorldSpaceHealthBar wsh = Instantiate(HealthBar, WorldSpaceHealthBarContainer);
            Actor a = actorList[i];
            wsh.Initialize(a, this);
            ActorHealthBar[a] = wsh;
            a.OnDeath += () => { ActorHealthBar[a].Close(); };
        }

        swapButton.OnClickEvent.AddListener(() => pc.ToggleToNextHero());
        pc.Input.Player.Swap.canceled += (_) => swapButton.Click();

        actionReactionWaitDisplay.Initialize(pc);

        //==================================================
        // Pop Ups
        //==================================================
        
        DuelManager.Instance.OnCharacterTakeDamage += (a, d) => CreateDamagePopUp(a, d.ToString(), DamageFeedbackType.Damage);
        DuelManager.Instance.OnCharacterSpecialDamageFeedback += (a, d, t) => CreateDamagePopUp(a, d, t);
        DuelManager.Instance.OnCharacterReceiveStatus += (a, b) => CreateStatusPopUp(a, b);
        DuelManager.Instance.OnCharacterActionCountAffected += (a, c) => CreateActionCountChangePopUp(a, c);
        DuelManager.Instance.OnCharacterSpecialStatus += (a, s) => CreateStatusPopUp(a, s);
        
        

        //Bag
        //BagMenu.Initialize(AssignedCharacter);

        //==================================================
        // Class/Character Skill Stuff
        //==================================================
        // if (AssignedCharacter.CharacterSkill != null)
        // {
        //     for (int i = 0; i < AssignedCharacter.CharacterSkill.NumberOfActions; i++)
        //     {
        //         int skillID = i + 100;
        //         SkillCard charSkillCard = Instantiate(SkillCardPrefab, soulflareLayout);
        //         //charSkillCard.InitializeCard(pc, skillID);
        //     }
        //     soulFlareText.text = AssignedCharacter.CharacterSkill.Name;
        // }

        pc.OnHeroChange += (a) =>
        {
            ToggleHeroSpecificUI(a);
        };

        foreach (Hero h in pc.ControllableCharacters)
        {
            h.OnMessage += playerAlerts.Show;

            h.OnReactionPrompt += (turn) =>
            {
                ReactionCanvas.SetUpReactionCanvas(turn, h);
            };

            h.OnCommitsReaction += (reaction) =>
            {
                ReactionCanvas.HandleHeroCommitsReaction(h);
            };

        }
        
        //==================================================
        // Action Order
        //==================================================
        actionOrder.Initialize(pc);

        DuelManager.Instance.OnActionOrderChanged += (a) =>
        {
            actionOrder.UpdateTurnOrder();
        };
        DuelManager.Instance.OnRoundStart += (a) =>
        {
            actionOrder.MakeNewRound(a);
        };

        roundBanner.Initialize();
        totalDamageTally.Initialize();

        //Action Order
        actionOrder.MakeNewRound(
            DuelManager.Instance.CurrentRound
        );

        pc.Input.Player.Lock.canceled += (_) => {
            HoverInfoBox.SetLock(!HoverInfoBox.Locked);
        };

        HoverInfoBox.transform.SetAsLastSibling();
        HoverInfoBox.Close();

    }

    private void ToggleHeroSpecificUI(Hero h)
    {
        if (heroSpecificUIFadeCoroutine != null)
        {
            StopCoroutine(heroSpecificUIFadeCoroutine);
        }

        Dictionary<CanvasGroup, float> startingAlphas = new();
        int topHeroUISiblingIndex = 0;

        foreach (HeroSpecificUI heroSpecificUI in HeroToUI.Values)
        {
            topHeroUISiblingIndex = Mathf.Max(
                topHeroUISiblingIndex,
                heroSpecificUI.transform.GetSiblingIndex());
        }

        foreach (KeyValuePair<Hero, HeroSpecificUI> pair in HeroToUI)
        {
            GameObject heroUI = pair.Value.gameObject;
            CanvasGroup canvasGroup = pair.Value.GetComponent<CanvasGroup>();
            bool isIncoming = ReferenceEquals(pair.Key, h);

            if (isIncoming)
            {
                if (!heroUI.activeSelf)
                {
                    canvasGroup.alpha = 0f;
                    heroUI.SetActive(true);
                }

                heroUI.transform.SetSiblingIndex(topHeroUISiblingIndex);
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
            }
            else
            {
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;

                if (!heroUI.activeSelf)
                {
                    canvasGroup.alpha = 0f;
                }
            }

            startingAlphas[canvasGroup] = canvasGroup.alpha;
        }

        heroSpecificUIFadeCoroutine = StartCoroutine(
            FadeHeroSpecificUIs(h, startingAlphas));
    }

    private IEnumerator FadeHeroSpecificUIs(
        Hero incomingHero,
        Dictionary<CanvasGroup, float> startingAlphas)
    {
        float elapsed = 0f;

        while (elapsed < HeroSpecificUIFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / HeroSpecificUIFadeDuration);
            float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

            foreach (KeyValuePair<Hero, HeroSpecificUI> pair in HeroToUI)
            {
                if (!ReferenceEquals(pair.Key, incomingHero))
                {
                    continue;
                }

                CanvasGroup canvasGroup = pair.Value.GetComponent<CanvasGroup>();
                canvasGroup.alpha = Mathf.Lerp(
                    startingAlphas[canvasGroup],
                    1f,
                    easedProgress);
            }

            yield return null;
        }

        foreach (KeyValuePair<Hero, HeroSpecificUI> pair in HeroToUI)
        {
            bool isIncoming = ReferenceEquals(pair.Key, incomingHero);
            CanvasGroup canvasGroup = pair.Value.GetComponent<CanvasGroup>();

            canvasGroup.alpha = isIncoming ? 1f : 0f;
            pair.Value.gameObject.SetActive(isIncoming);
        }

        heroSpecificUIFadeCoroutine = null;
    }

    public void Highlight(Actor a)
    {
        if (a == null)
        {
            if (highlighted != null) 
            {
                ActorHealthBar[highlighted].ToggleTo(false);
                highlighted = null;
                return;
            }
        }
        else
        {
            if (ActorHealthBar.ContainsKey(a))
            {
                if (highlighted != null)
                {
                    ActorHealthBar[highlighted].ToggleTo(false);
                }
                ActorHealthBar[a].ToggleTo(true);
                highlighted = a;
            }
        }
    }

    // public void ToggleNameCardTo(int DuelID)
    // {
    //     for (int i = 0; i < nameCards.Length; i++)
    //     {
    //         if (i == DuelID || i == AssignedCharacter.DuelID)
    //         {
    //             nameCards[i].gameObject.SetActive(true);
    //         } 
    //         else
    //         {
    //             nameCards[i].gameObject.SetActive(false);
    //         }
            
    //     }
    // }

    public void CreateActionCountChangePopUp(Actor a, int change)
    {
        StatusPopUp spu = Instantiate(actionCountChangePopUp, WorldPopUpContainer);
        spu.InitializeActionCountChange(a, change, this);
    }
    public void CreateStatusPopUp(Actor a, Buff b)
    {
        if (b.Name == null) return;
        StatusPopUp spu = Instantiate(statusPopUp, WorldPopUpContainer);
        spu.InitializeBuff(a, b, this);
    }

    public void CreateStatusPopUp(Actor a, string s)
    {
        StatusPopUp spu = Instantiate(statusPopUp, WorldPopUpContainer);
        spu.InitializeBuff(a, s, this);
    }
    public void CreateDamagePopUp(ITargetable a, int damage)
    {
        DamagePopUp dpu = Instantiate(damagePopUp, WorldPopUpContainer);
        Vector2 canvasPos = WorldToCanvasSpace(a.ObjectTransform.position + Vector3.up * 3f);
        dpu.InitializeDamagePopUp(
            damage.ToString(),
            1f,
            canvasPos,
            damage,
            DamageFeedbackType.Damage);
    }

    public void CreateDamagePopUp(
        ITargetable a,
        string damageText,
        DamageFeedbackType type)
    {
        DamagePopUp dpu = Instantiate(damagePopUp, WorldPopUpContainer);
        Vector2 canvasPos = WorldToCanvasSpace(a.ObjectTransform.position + Vector3.up * 3f);
        dpu.InitializeDamagePopUp(damageText, 1f, canvasPos, -1, type);
    }


    public void PlayEndScreen(bool win)
    {
        HeroSpecificUI.HideActionCanvas();
        
        actionOrder.gameObject.SetActive(false);
        totalDamageTally.gameObject.SetActive(false);
        profilePicture.gameObject.SetActive(false);
        actionReactionWaitDisplay.gameObject.SetActive(false);
        endScreen.Play(win);
    }

    public Vector2 WorldToCanvasSpace(Vector3 worldSpace)
    {
        Vector3 ViewportPosition = mainCamera.WorldToViewportPoint(worldSpace);
        Vector2 localPoint =new Vector2(
        (ViewportPosition.x * maincanvas.sizeDelta.x)-(maincanvas.sizeDelta.x*0.5f),
        (ViewportPosition.y * maincanvas.sizeDelta.y)-(maincanvas.sizeDelta.y*0.5f));
        return localPoint;
    }
}

public enum CanvasMenuState
{
    Main,
    Basic,
    Weapon,
    SoulFlare,
    Bag,
    Reaction, 
}

