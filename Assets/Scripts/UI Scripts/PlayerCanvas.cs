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
    [SerializeField] private PlayerController pc;
    public HoverInfoBox HoverInfoBox;

    [Header("Prefabs")]
    [SerializeField] private UINameCard ownerNameCard;
    [SerializeField] private GameObject EnemyUIPrefab;
    [SerializeField] private GameObject EnemyUIContainer;
    [SerializeField] private PlayerAlerts playerAlerts;
    [SerializeField] private BasicActionsCanvas basicActionsCanvas;

    [Header("Weapon Canvas")]
    [SerializeField] private WeaponCanvas weaponCanvas;
    //[SerializeField] private WeaponCanvas weaponSelectorForReactions;
    [SerializeField] private TextMeshProUGUI blockFocusText;
    [SerializeField] private TextMeshProUGUI dodgeFocusText;
    [SerializeField] private TextMeshProUGUI parryFocusText;

    // [Header("Soul Flare")]
    // [SerializeField] private Transform soulflareLayout;
    // [SerializeField] private TextMeshProUGUI soulFlareText;

    [Header("Action Order")]
    [SerializeField] private ActionOrder actionOrder;

    [Header("Turn Declaration")]
    [SerializeField] private Transform turnDeclarationContent;
    [SerializeField] private CustomHorizontalLayout chl;
    [SerializeField] private GameObject turnDeclaration;
    [SerializeField] public ReactionCanvas ReactionCanvas;
    [SerializeField] private Camera thisCamera;
    [SerializeField] private GameObject addTrail;
    [SerializeField] private GameObject removalBurst;

    [Header("Other Stuff")]
    [SerializeField] private TotalDamageTally totalDamageTally;
    [SerializeField] private ActionReactionWaitDisplay actionReactionWaitDisplay;
    [SerializeField] private BasicCanvas cancelButton;
    [SerializeField] private List<BasicActionButton> basicActionButtons;
    public SelectableButtonGroup menuButtonGroup;
    [SerializeField] private EndTurnButton endTurnButton;
    [SerializeField] public InputInfo inputInfo;

    [SerializeField] public RoundBanner roundBanner;

    //Private
    private Hero AssignedCharacter;
    private Hero[] players;
    private UINameCard[] nameCards;
    private float[] whiteDelay;
    private Coroutine[] whiteBarCoroutine;
    private int ownerID;
    public void InitializeCanvas()
    {
        AssignedCharacter = pc.AssignedCharacter;
        dm = DuelManager.Instance;
        players = dm.PlayerArray();
        ownerID = (int)AssignedCharacter.DuelID;
        nameCards = new UINameCard[players.Length];
        whiteDelay = new float[players.Length];
        whiteBarCoroutine = new Coroutine[players.Length];

        for (int i = 0; i < players.Length; i++)
        {
            whiteDelay[i] = Mathf.Infinity;
            if (i != ownerID)
            {
                GameObject g = Instantiate(EnemyUIPrefab, EnemyUIContainer.transform);
                nameCards[i] = g.GetComponent<UINameCard>();
            }
            else
            {
                nameCards[i] = ownerNameCard;
            }
            int d = i;
            players[i].OnHealthChanged += (a, b, c) => UpdateHPSlider(d);
            nameCards[i].nameText.text = players[i].Name;
            nameCards[i].Icon.sprite = players[i].Icon; 
            //nameCards[i].ActionCountContainer.InitializeActionCountContainer();
            
            players[i].OnSTMChanged += (a) => UpdateSTMSlider(d);
            players[i].OnPoiseChanged += (a) => UpdatePoiseSlider(d);

            // players[i].OnActionCountChanged += (b, a) => nameCards[d].ActionCountContainer.UpdateActionCount(a);
            // players[i].ghost.OnActionCountChanged += (b, a) => nameCards[d].ActionCountContainer.UpdateHoveredActionCount(b, a);
            players[i].ghost.OnSTMChanged += (a) => { UpdatePotentialSTMSlider(d); };
            
            blockFocusText.text = AssignedCharacter.BlockFocus + "";
            dodgeFocusText.text = AssignedCharacter.DodgeFocus + "";
            parryFocusText.text = AssignedCharacter.ParryFocus + "";
            players[i].OnBlockFocusChanged += (a) => { blockFocusText.text = a + ""; };
            players[i].OnDodgeFocusChanged += (a) => { dodgeFocusText.text = a + ""; };
            players[i].OnParryFocusChanged += (a) => { parryFocusText.text = a + ""; };
            nameCards[i].ResetSliders(players[i]);
        }

        weaponCanvas.InitializeWeaponSelector(AssignedCharacter, pc);

        if (AssignedCharacter.CharacterSkill != null)
        {
            // for (int i = 0; i < AssignedCharacter.CharacterSkill.NumberOfActions; i++)
            // {
            //     int skillID = i + 100;
            //     SkillCard charSkillCard = Instantiate(SkillCardPrefab, soulflareLayout);
            //     //charSkillCard.InitializeCard(pc, skillID);
            // }
            // soulFlareText.text = AssignedCharacter.CharacterSkill.Name;
        }
 
        AssignedCharacter.OnAddAction += (a) => AddTurnDeclaration(a);
        AssignedCharacter.OnRemoveAction += (a) => RemoveTurnDeclaration();
        AssignedCharacter.OnDeclareTurn += (a) => ClearTurnDeclaration();

        AssignedCharacter.OnReactionPrompt += (a) =>
        {
            ReactionCanvas.gameObject.SetActive(true);
            ReactionCanvas.InitiailzeReactionCanvas(a);
        };
        AssignedCharacter.OnDeclareReaction += (a) =>
        {
            ReactionCanvas.gameObject.SetActive(false);
        };
        DuelManager.Instance.OnActionOrderChanged += (a) =>
        {
            actionOrder.UpdateTurnOrder();
        };
        DuelManager.Instance.OnRoundStart += (a) =>
        {
            actionOrder.MakeNewRound(a);
        };

        roundBanner.Initialize();
        basicActionsCanvas.Initialize(pc);
        totalDamageTally.Initialize();
        actionReactionWaitDisplay.Initialize(this.pc);

        ownerNameCard.STMText.text = AssignedCharacter.STM + "/" + AssignedCharacter.MaxSTM; 
        ownerNameCard.HPText.text = AssignedCharacter.HP + "/" + AssignedCharacter.MaxHP;
        AssignedCharacter.ghost.OnSTMChanged += (a) => {ownerNameCard.STMText.text = AssignedCharacter.STM + "/" + AssignedCharacter.MaxSTM; };
        AssignedCharacter.OnHealthChanged += (a, b, c) => {ownerNameCard.HPText.text = AssignedCharacter.HP + "/" + AssignedCharacter.MaxHP; };

        ownerNameCard.ActionCountContainer.InitializeActionCountContainer(AssignedCharacter);

        //pc.AssignedCharacter.OnHoverAction += (a) => cancelButton.Open();
        pc.AssignedCharacter.OnDeclareTurn += (a) => cancelButton.Close();
        pc.AssignedCharacter.OnDeclareReaction += (a) => cancelButton.Close();
        cancelButton.Close();

        menuButtonGroup.Select(0);

        endTurnButton.Initialize(pc);

        foreach(BasicActionButton b in basicActionButtons)
        {
            b.Initialize(pc);
        }

        DuelManager.Instance.InitSetUpActionOrder(actionOrder);
        ToggleNameCardTo(-1);

    }
    void Update()
    {
    }

    public void ToggleNameCardTo(int DuelID)
    {
        for (int i = 0; i < nameCards.Length; i++)
        {
            if (i == DuelID || i == AssignedCharacter.DuelID)
            {
                nameCards[i].gameObject.SetActive(true);
            } 
            else
            {
                nameCards[i].gameObject.SetActive(false);
            }
            
        }
    }

    public void UpdateSTMSlider(int playerID)
    {
        StartCoroutine(LerpSTMSlider(nameCards[playerID].STMSlider, players[playerID], 0.4f));
    }

    private Coroutine pSTMco;
    public void UpdatePotentialSTMSlider(int playerID)
    {
        if (pSTMco != null) StopCoroutine(pSTMco);
        pSTMco = StartCoroutine(LerpPotentialSTMSlider(nameCards[playerID].PotentialSTMSlider, players[playerID], 0.25f));
    }
    private IEnumerator LerpPotentialSTMSlider(Slider s, Hero p, float duration)
    {
        yield return new WaitForSeconds(0.2f);
        float a = s.value;
        float b = ((float)p.ghost.STM) / ((float)p.MaxSTM);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            s.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        s.value = b;
        pSTMco = null;
    }
    public void UpdatePoiseSlider(int playerID)
    {
        StartCoroutine(LerpPoiseSlider(nameCards[playerID].poiseSlider, players[playerID], 0.1f));
    }

    public void UpdateHPSlider(int playerID)
    {
        whiteDelay[playerID] = 0.5f;
        if (whiteBarCoroutine[playerID] != null)
        {
            StopCoroutine(whiteBarCoroutine[playerID]);
        }
        whiteBarCoroutine[playerID] = StartCoroutine(LerpWhiteSlider(playerID, players[playerID]));
        StartCoroutine(LerpPrimarySlider(nameCards[playerID].HPRedSlider, playerID, 0.15f));
    }

    private IEnumerator LerpPoiseSlider(Slider s, Hero p, float duration)
    {
        float a = s.value;
        float b = (float)p.Poise / (float)p.MaxPoise;
        while (s.value > b)
        {
            b = (float)p.Poise / (float)p.MaxPoise;
            s.value -= 1f * Time.deltaTime;
            yield return null;
        }
        s.value = b;
    }

    private IEnumerator LerpSTMSlider(Slider s, Hero p, float duration)
    {
        float a = s.value;
        float b = (float)p.STM / (float)p.MaxSTM;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            s.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        s.value = b;
    }
    
    private IEnumerator LerpPrimarySlider(Slider s1, int playerID, float duration)
    {
        Hero p = players[playerID];
        float a = s1.value;
        float b = (float)p.HP / (float)p.MaxHP;
        float elapsed = 0f;
        s1.value = a;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            s1.value = Mathf.Lerp(a, b, elapsed / duration);
            yield return null;
        }
        s1.value = b; // Ensure it ends exactly at b
        //UpdatePoiseSlider(playerID);
    }
    private IEnumerator LerpWhiteSlider(int playerID, Hero p)
    {
        while (whiteDelay[playerID] > 0)
        {
            whiteDelay[playerID] -= Time.deltaTime;
            yield return null;
        }

        Slider s2 = nameCards[playerID].HPWhiteSlider;
        float a = s2.value;
        float b = (float)p.HP / (float)p.MaxHP;
        s2.value = a;
        //yield return new WaitForSeconds(0.6f);
        while (s2.value > b)
        {
            s2.value -= 0.4f * Time.deltaTime;
            yield return null;
        }

        s2.value = b;
        whiteDelay[playerID] = Mathf.Infinity;
        whiteBarCoroutine[playerID] = null;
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
            thisCamera,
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
        foreach (SimpleAction a in AssignedCharacter.DeclaredTurn)
        {
            AddTurnDeclaration(a);
        }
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
