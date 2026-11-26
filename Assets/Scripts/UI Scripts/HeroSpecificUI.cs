using System.Collections.Generic;
using UnityEngine;

public class HeroSpecificUI : MonoBehaviour
{
    [Header("Action Canvas")]
    [SerializeField] private RectTransform actionCanvas;
    [SerializeField] private WeaponCanvas weaponCanvas;
    [SerializeField] private BasicActionsCanvas basicActionsCanvas;
    [SerializeField] private UINameCard ownerNameCard;
    [SerializeField] private SelectableButtonGroup menuButtonGroup;
    [SerializeField] private EndTurnButton endTurnButton;
    [SerializeField] private InputInfo inputInfo;
    [SerializeField] private CanvasToggler mainToggler;

    [Header("Turn Declaration")]
    [SerializeField] private Transform turnDeclarationContent;
    [SerializeField] private CustomHorizontalLayout turnDeclarationLayout;
    [SerializeField] private GameObject turnDeclaration;
    [SerializeField] private GameObject addTrail;
    [SerializeField] private GameObject removalBurst;

    [SerializeField] private BasicCanvas cancelButton;

    public WeaponCanvas WeaponCanvas => weaponCanvas;
    public InputInfo InputInfo => inputInfo;
    public SelectableButtonGroup MenuButtonGroup => menuButtonGroup;
    public SelectableButtonGroup CurrentMenusButtonGroup { get; private set; }

    private readonly Dictionary<GameObject, AddTokenTrail> tokenToTrail = new();
    private PlayerCanvas playerCanvas;
    private PlayerController playerController;
    private Hero assignedCharacter;

    public void Initialize(PlayerController controller, Hero hero, PlayerCanvas canvas)
    {
        gameObject.SetActive(true);
        playerController = controller;
        assignedCharacter = hero;
        playerCanvas = canvas;

        ownerNameCard.Initialize(controller, assignedCharacter);
        weaponCanvas.InitializeWeaponSelector(assignedCharacter, playerController, mainToggler);
        basicActionsCanvas.Initialize(playerController, assignedCharacter);
        inputInfo.Close();

        assignedCharacter.OnAddAction += AddTurnDeclaration;
        assignedCharacter.OnRemoveAction += _ => RemoveTurnDeclaration();
        assignedCharacter.OnDeclareTurn += _ => ClearTurnDeclaration();
        assignedCharacter.OnDeclareTurn += _ => cancelButton.Close();
        assignedCharacter.OnCommitsReaction += _ => cancelButton.Close();
        cancelButton.Close();

        menuButtonGroup.Select(0);
        endTurnButton.Initialize(playerController, assignedCharacter);

        playerController.Input.Player.Weapon1.canceled += _ => SelectMenuButton(1);
        playerController.Input.Player.Weapon2.canceled += _ => SelectMenuButton(2);
        playerController.Input.Player.Weapon3.canceled += _ => SelectMenuButton(3);
        playerController.Input.Player.Weapon4.canceled += _ => SelectMenuButton(4);
        playerController.Input.Player.Weapon5.canceled += _ => SelectMenuButton(5);
        playerController.Input.Player.Weapon6.canceled += _ => SelectMenuButton(6);
        playerController.Input.Player.Basic.canceled += _ => SelectMenuButton(0);

        playerController.Input.Player.Skill1.performed += _ => SelectSkillButton(0);
        playerController.Input.Player.Skill2.performed += _ => SelectSkillButton(1);
        playerController.Input.Player.Skill3.performed += _ => SelectSkillButton(2);
        playerController.Input.Player.Skill4.performed += _ => SelectSkillButton(3);
        playerController.Input.Player.Skill5.performed += _ => SelectSkillButton(4);
        playerController.Input.Player.Skill6.performed += _ => SelectSkillButton(5);
    }

    private void SelectMenuButton(int index)
    {
        if (gameObject.activeInHierarchy)
            menuButtonGroup.Select(index);
    }

    private void SelectSkillButton(int index)
    {
        if (gameObject.activeInHierarchy)
            CurrentMenusButtonGroup?.Select(index);
    }

    public void SetCurrentButtonGroup(SelectableButtonGroup buttonGroup)
    {
        CurrentMenusButtonGroup = buttonGroup;
    }

    public void SearchChildForButtonGroup(GameObject parent)
    {
        WeaponButtonsMenu menu = parent.GetComponentInChildren<WeaponButtonsMenu>();
        CurrentMenusButtonGroup = menu.actionsButtonGroup;
    }

    public void OpenCancelButton()
    {
        cancelButton.Open();
    }

    public void CancelButtonClick()
    {
        playerController.CancelAction();
        CurrentMenusButtonGroup?.Select(null);
    }

    public void RemoveButtonClick() {
        playerController.UndoRemoveAction();
    }

    public void HideActionCanvas()
    {
        actionCanvas.gameObject.SetActive(false);
    }

    public void AddTurnDeclaration(SimpleAction action)
    {
        GameObject tokenPrefab = action.Token != null ? action.Token : GeneralInfoManager.Instance.GetToken("Generic");
        GameObject token = Instantiate(tokenPrefab, turnDeclarationContent);
        turnDeclarationLayout.Add(token);

        GameObject trail = Instantiate(addTrail, playerCanvas.transform);
        AddTokenTrail tokenTrail = trail.GetComponent<AddTokenTrail>();
        tokenToTrail[token] = tokenTrail;

        RectTransform canvasRect = playerCanvas.GetComponent<RectTransform>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            Input.mousePosition,
            playerCanvas.UICamera,
            out Vector2 start);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            RectTransformUtility.WorldToScreenPoint(null, token.transform.position),
            null,
            out Vector2 end);

        tokenTrail.Init(start, end, token);
        token.SetActive(false);
    }

    public void UpdateTurnDeclaration()
    {
        ClearTurnDeclaration();
        foreach (SimpleAction action in assignedCharacter.DeclaredActions)
        {
            AddTurnDeclaration(action);
        }
    }

    public void RemoveTurnDeclaration()
    {
        if (turnDeclarationContent.childCount == 0)
        {
            return;
        }

        GameObject toRemove = turnDeclarationContent.GetChild(turnDeclarationContent.childCount - 1).gameObject;
        GameObject removalParticles = Instantiate(removalBurst, playerCanvas.transform);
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
        turnDeclarationLayout.RemoveLast();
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

        turnDeclarationLayout.Clear();
        tokenToTrail.Clear();
    }
}
