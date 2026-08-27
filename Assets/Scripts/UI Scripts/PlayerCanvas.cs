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
    [SerializeField] private PlayerController pc;
    public HoverInfoBox HoverInfoBox;
    [SerializeField] private Camera uiCamera;
    [SerializeField] private Camera mainCamera;
    [SerializeField] public ReactionCanvas ReactionCanvas;
    [SerializeField] private RectTransform maincanvas;
    [SerializeField] private EndScreen endScreen;
    public RectTransform overlayCanvas;

    [Header("Action Canvas")]
    public RectTransform ActionCanvas;
    [SerializeField] public WeaponCanvas weaponCanvas;
    [SerializeField] private BasicActionsCanvas basicActionsCanvas;
    [SerializeField] private UINameCard ownerNameCard;
    //[SerializeField] private WeaponCanvas weaponSelectorForReactions;
    [SerializeField] public SelectableButtonGroup menuButtonGroup;
    [SerializeField] private EndTurnButton endTurnButton;
    [SerializeField] public InputInfo inputInfo;
    [SerializeField] public CanvasToggler mainToggler;
    [SerializeField] public BagMenu BagMenu;

    [Header("World Space Stuff")]
    [SerializeField] private WorldSpaceHealthBar HealthBar;
    [SerializeField] private Transform WorldSpaceHealthBarContainer;
    [SerializeField] private DamagePopUp damagePopUp;
    [SerializeField] private StatusPopUp statusPopUp;
    [SerializeField] private StatusPopUp actionCountChangePopUp;
    [SerializeField] private Transform WorldPopUpContainer;

    [Header("Action Order")]
    [SerializeField] private ActionOrder actionOrder;

    [Header("Turn Declaration")]
    [SerializeField] private Transform turnDeclarationContent;
    [SerializeField] private CustomHorizontalLayout chl;
    [SerializeField] private GameObject turnDeclaration;
    [SerializeField] private GameObject addTrail;
    [SerializeField] private GameObject removalBurst;

    [Header("Other Stuff")]
    [SerializeField] private TotalDamageTally totalDamageTally;
    [SerializeField] private ActionReactionWaitDisplay actionReactionWaitDisplay;
    [SerializeField] public BasicCanvas cancelButton;
    [SerializeField] private List<BasicActionButton> basicActionButtons;
    [SerializeField] public RoundBanner roundBanner;
    [SerializeField] private PlayerAlerts playerAlerts;

    public SelectableButtonGroup currentMenusButtonGroup;

    //Private
    private Hero AssignedCharacter;
    private Hero[] players;
    private int ownerID;
    public Actor highlighted;
    private Dictionary<Actor, WorldSpaceHealthBar> ActorHealthBar;

    public void InitializeCanvas()
    {
        AssignedCharacter = pc.AssignedCharacter;
        dm = DuelManager.Instance;
        players = dm.PlayerArray();
        ownerID = (int)AssignedCharacter.DuelID;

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

        //==================================================
        // Pop Ups
        //==================================================
        
        DuelManager.Instance.OnCharacterTakeDamage += (a, d) => CreateDamagePopUp(a, d.ToString(), DamageFeedbackType.Damage);
        DuelManager.Instance.OnCharacterSpecialDamageFeedback += (a, d, t) => CreateDamagePopUp(a, d, t);
        DuelManager.Instance.OnCharacterReceiveStatus += (a, b) => CreateStatusPopUp(a, b);
        DuelManager.Instance.OnCharacterActionCountAffected += (a, c) => CreateActionCountChangePopUp(a, c);
        DuelManager.Instance.OnCharacterSpecialStatus += (a, s) => CreateStatusPopUp(a, s);


        //==================================================
        // Action Canvas Set Up
        //==================================================
        ownerNameCard.Initialize(AssignedCharacter);        
        actionReactionWaitDisplay.Initialize(pc);

        weaponCanvas.InitializeWeaponSelector(AssignedCharacter, pc, mainToggler);
        basicActionsCanvas.Initialize(pc);

        inputInfo.Close();

        //Action Declaration
        AssignedCharacter.OnAddAction += (a) => AddTurnDeclaration(a);
        AssignedCharacter.OnRemoveAction += (a) => RemoveTurnDeclaration();
        AssignedCharacter.OnDeclareTurn += (a) => ClearTurnDeclaration();

        pc.AssignedCharacter.OnDeclareTurn += (a) => cancelButton.Close();
        pc.AssignedCharacter.OnDeclareReaction += (a) => cancelButton.Close();
        cancelButton.Close();

        menuButtonGroup.Select(0);

        endTurnButton.Initialize(pc);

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
    
        AssignedCharacter.OnReactionPrompt += (a) =>
        {
            ReactionCanvas.gameObject.SetActive(true);
            ReactionCanvas.InitiailzeReactionCanvas(a);
        };

        AssignedCharacter.OnDeclareReaction += (a) =>
        {
            ReactionCanvas.gameObject.SetActive(false);
        };

        //==================================================
        // Action Order
        //==================================================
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

        foreach(BasicActionButton b in basicActionButtons)
        {
            b.Initialize(pc);
        }


        //Action Order
        actionOrder.MakeNewRound(
            DuelManager.Instance.CurrentRound
        );

        //Keyboard Shortcuts

        
        pc.Input.Player.Weapon1.canceled += _ =>
        {
            menuButtonGroup.Select(1);
        };

        pc.Input.Player.Weapon2.canceled += _ =>
        {
            menuButtonGroup.Select(2);
        };

        pc.Input.Player.Weapon3.canceled += _ =>
        {
            menuButtonGroup.Select(3);
        };

        pc.Input.Player.Weapon4.canceled += _ =>
        {
            menuButtonGroup.Select(4);
        };

        pc.Input.Player.Weapon5.canceled += _ =>
        {
            menuButtonGroup.Select(5);
        };

        pc.Input.Player.Weapon6.canceled += _ =>
        {
            menuButtonGroup.Select(6);
        };

        pc.Input.Player.Basic.canceled += _ =>
        {
            menuButtonGroup.Select(0);
        };


        pc.Input.Player.Skill1.performed += _ =>
        {
            currentMenusButtonGroup.Select(0);
        };

        pc.Input.Player.Skill2.performed += _ =>
        {
            currentMenusButtonGroup.Select(1);
        };
        
        pc.Input.Player.Skill3.performed += _ =>
        {
            currentMenusButtonGroup.Select(2);
        };

        pc.Input.Player.Skill4.performed += _ =>
        {
            currentMenusButtonGroup.Select(3);
        };

        pc.Input.Player.Skill5.performed += _ =>
        {
            currentMenusButtonGroup.Select(4);
        };

        pc.Input.Player.Skill6.performed += _ =>
        {
            currentMenusButtonGroup.Select(5);
        };
    }


    public void SetCurrentButtonGroup(SelectableButtonGroup sbg)
    {
        currentMenusButtonGroup = sbg;
    }

    public void SearchChildForButtonGroup(GameObject g)
    {
        WeaponButtonsMenu wbm = g.GetComponentInChildren<WeaponButtonsMenu>();
        currentMenusButtonGroup = wbm.actionsButtonGroup;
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

    public void CancelButtonClick()
    {
        pc.CancelAction();
        currentMenusButtonGroup.Select(null);
    }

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


    Dictionary<GameObject, AddTokenTrail> tokenToTrail = new Dictionary<GameObject, AddTokenTrail>();
    public void AddTurnDeclaration(SimpleAction a)
    {
        GameObject tokenPrefab = a.Token != null ? a.Token : TokenManager.Instance.GenericToken;
        GameObject token = Instantiate(tokenPrefab, turnDeclarationContent);
        chl.Add(token);

        GameObject trail = Instantiate(addTrail, this.transform);
        AddTokenTrail att = trail.GetComponent<AddTokenTrail>();
        tokenToTrail[token] = att;

        RectTransform rect = this.GetComponent<RectTransform>();
        Vector2 start;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect,
            Input.mousePosition,
            uiCamera,
            out start
        );

        Vector2 end;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect,
            RectTransformUtility.WorldToScreenPoint(null, token.transform.position),
            null,
            out end
        );
        // Vector2 end = token.GetComponent<RectTransform>().position;
        //Debug.Log(start + " "  + end);
        att.Init(start, end, token);
        token.SetActive(false);
    }
    public void UpdateTurnDeclaration()
    {
        ClearTurnDeclaration();
        foreach (SimpleAction a in AssignedCharacter.DeclaredActions)
        {
            AddTurnDeclaration(a);
        }
    }

    public void PlayEndScreen(bool win)
    {
        if (win)
        {
            Debug.Log(AssignedCharacter.Name + " WIN");
        }
        else
        {
            Debug.Log(AssignedCharacter.Name + "LOSE");
        }
        ActionCanvas.gameObject.SetActive(false);
        actionOrder.gameObject.SetActive(false);
        totalDamageTally.gameObject.SetActive(false);
        actionReactionWaitDisplay.gameObject.SetActive(false);
        
        endScreen.Play(win);
    }

    public void RemoveTurnDeclaration()
    {
        if (turnDeclarationContent.childCount > 0)
        {
            GameObject toRemove = turnDeclarationContent.GetChild(turnDeclarationContent.childCount - 1).gameObject;
            GameObject removalParticles = Instantiate(removalBurst, this.transform);
            if (tokenToTrail.TryGetValue(toRemove, out AddTokenTrail trail) && trail != null)
            {
                removalParticles.transform.position = trail.transform.position;
                trail.Stop();
            } 
            else
            {
                removalParticles.transform.position = toRemove.transform.position;
            }

            tokenToTrail.Remove(toRemove);

            chl.RemoveLast();
        }
    }

    public void ClearTurnDeclaration()
    {
        foreach (AddTokenTrail trail in tokenToTrail.Values)
        {
            if (trail != null)
            {
                trail.Stop();
            }
        }

        chl.Clear();
        tokenToTrail.Clear();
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

