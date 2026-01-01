using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class PlayerCanvas : MonoBehaviour
{
    private DuelManager dm;

    [Header("References")]
    [SerializeField] private PlayerController pc;
    [SerializeField] private UINameCard ownerNameCard;
    [SerializeField] private GameObject EnemyUIPrefab;
    [SerializeField] private GameObject EnemyUIContainer;
    [SerializeField] private PlayerAlerts playerAlerts;
    [SerializeField] private ActionCountContainer actionCountContainer;
    [SerializeField] private SkillCard SkillCardPrefab;

    [Header("Right Hand Menu")]
    [SerializeField] private GameObject buttons;
    [SerializeField] private GameObject[] screens;

    [Header("Weapon Canvas")]
    [SerializeField] private GameObject weaponCard;
    [SerializeField] private Transform weaponCanvasLayout;
    [SerializeField] private Transform reactionWeaponsLayout;
    [SerializeField] private TextMeshProUGUI blockFocusText;
    [SerializeField] private TextMeshProUGUI dodgeFocusText;
    [SerializeField] private TextMeshProUGUI parryFocusText;

    [Header("Soul Flare")]
    [SerializeField] private Transform soulflareLayout;

    [Header("Action Order")]
    [SerializeField] private ActionOrder actionOrder;

    [Header("Turn Declaration")]
    [SerializeField] private Transform turnDeclarationContent;
    [SerializeField] private GameObject turnDeclaration;
    [SerializeField] private ReactionCanvas reactionCanvas;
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
            nameCards[i].ActionCountContainer.InitializeActionCountContainer();
            
            
            players[i].OnSTMChanged += (a) => UpdateSTMSlider(d);
            players[i].OnPoiseChanged += (a) => UpdatePoiseSlider(d);

            players[i].OnActionCountChanged += (b, a) => nameCards[d].ActionCountContainer.UpdateActionCount(a);
            players[i].ghost.OnActionCountChanged += (b, a) => nameCards[d].ActionCountContainer.UpdateHoveredActionCount(b, a);
            players[i].ghost.OnSTMChanged += (a) => UpdatePotentialSTMSlider(d);
            
            blockFocusText.text = AssignedCharacter.BlockFocus + "";
            dodgeFocusText.text = AssignedCharacter.DodgeFocus + "";
            parryFocusText.text = AssignedCharacter.ParryFocus + "";
            players[i].OnBlockFocusChanged += (a) => { blockFocusText.text = a + ""; };
            players[i].OnDodgeFocusChanged += (a) => { dodgeFocusText.text = a + ""; };
            players[i].OnParryFocusChanged += (a) => { parryFocusText.text = a + ""; };
            nameCards[i].ResetSliders(players[i]);
        }
        int ind = 1;
        foreach (IWeapon weapon in AssignedCharacter.Hands)
        {
            if (weapon != null)
            {
                GameObject g = Instantiate(weaponCard, weaponCanvasLayout);
                g.GetComponent<WeaponCard>().InitializeWeaponCard(pc, weapon, ind);

                GameObject g1 = Instantiate(weaponCard, reactionWeaponsLayout);
                g1.GetComponent<WeaponCard>().InitializeWeaponCardForReactions(pc, weapon, ind);
                ind++;
            }
        }

        if (AssignedCharacter.CharacterSkill != null)
        {
            for (int i = 0; i < AssignedCharacter.CharacterSkill.NumberOfActions; i++)
            {
                int skillID = i + 100;
                SkillCard charSkillCard = Instantiate(SkillCardPrefab, soulflareLayout);
                charSkillCard.InitializeCard(pc, skillID);
            }
        }
 
        AssignedCharacter.OnAddAction += (a) => AddTurnDeclaration(a);
        AssignedCharacter.OnRemoveAction += (a) => UpdateTurnDeclaration();
        AssignedCharacter.OnDeclareTurn += (a) => ClearTurnDeclaration();

        AssignedCharacter.OnTurnPrompt += () =>
        {
            turnDeclaration.SetActive(true);
            playerAlerts.WriteAlert("Your Turn");
            ToggleRightHandToScreen(-1);
        };
        AssignedCharacter.OnReactionPrompt += (a) =>
        {
            turnDeclaration.SetActive(false);
            playerAlerts.WriteAlert("React to enemy attacks!");
            reactionCanvas.gameObject.SetActive(true);
            reactionCanvas.InitiailzeReactionCanvas(a);
            ToggleRightHandToScreen(3);
        };
        AssignedCharacter.OnDeclareTurn += (a) =>
        {
            playerAlerts.WriteAlert("...");
        };
        AssignedCharacter.OnDeclareReaction += (a) =>
        {
            reactionCanvas.gameObject.SetActive(false);
        };
        DuelManager.Instance.OnActionOrderChanged += (a) =>
        {
            actionOrder.UpdateTurnOrder();
        };
        DuelManager.Instance.OnNewRound += (a) =>
        {
            actionOrder.MakeNewRound(a);
        };
        DuelManager.Instance.InitSetUpActionOrder(actionOrder);
        ToggleRightHandToScreen(-1);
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
        float b = (float)p.HP / (float)p.MaxHealth;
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
        float b = (float)p.HP / (float)p.MaxHealth;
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

    public void AddTurnDeclaration(IAction a)
    {
        if (a.Token == null)
        {
            Instantiate(TokenManager.Instance.GenericToken, turnDeclarationContent);
        }
        else
        {
            Instantiate(a.Token, turnDeclarationContent);
        }
    }

    public void UpdateTurnDeclaration()
    {
        ClearTurnDeclaration();
        foreach (IAction a in AssignedCharacter.DeclaredTurn)
        {
            AddTurnDeclaration(a);
        }
    }

    public void ClearTurnDeclaration()
    {
        List<GameObject> children = new List<GameObject>();

        foreach (Transform child in turnDeclarationContent)
        {
            children.Add(child.gameObject);
        }
        foreach (GameObject child in children)
        {
            Destroy(child);
        }
    }

    public void ToggleRightHandToScreen(int ind)
    {
        if (ind == -1)
        {
            buttons.SetActive(true);
            foreach (GameObject g in screens)
            {
                g.SetActive(false);
            }
        }
        else
        {
            buttons.SetActive(false);
            for (int i = 0; i < screens.Length; i++)
            {
                if (i == ind)
                {
                    screens[i].SetActive(true);
                }
                else
                {
                    screens[i].SetActive(false);
                }
                
            }
        }
    }
}
