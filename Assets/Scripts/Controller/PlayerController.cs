using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;


public class PlayerController : MonoBehaviour, Controller
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Hero AssignedCharacter;
    private List<Hero> controllableCharacters;
    public IReadOnlyList<Hero> ControllableCharacters => controllableCharacters;
    [SerializeField] private PlayerCanvas playerCanvas;
    public PlayerCanvas PlayerCanvas => playerCanvas;
    public IInputPromptService InputPrompts => playerCanvas.HeroSpecificUI.InputInfo;
    public IBagService BagService => playerCanvas.HeroSpecificUI.WeaponCanvas;
    public IQueryOptionHandler QueryOptionHandler => playerCanvas.PlayerQuery;
    private Reaction currReaction;
    private IHitBit currReactingTo;
    public CameraWrapper PlayerCamera;
    public IndicatorManager im;
    public IIndicatorService Indicators => im;
    public PCInputMode pcInputMode {get; private set;}
    public PlayerInput Input => _input;
    private PlayerInput _input;
    private IInputHandler currActionInput;
    public InputAction mousePosAction;
    private InputAction mouseDragAction;
    private InputAction midClickAction;
    void Awake()
    {
        _input = new PlayerInput();
    }

    private bool isPointerOverGameObject;
    public void SetHeroes(List<Hero> assignedHeroes)
    {
        AssignedCharacter = assignedHeroes[0];
        controllableCharacters = assignedHeroes;
    }
    public void InitializeController()
    {
        // Handle the hero switch before the UI handles the turn prompt. Otherwise
        // ToggleToHero cancels the input handler that the preselected Move button
        // installs later in the same event invocation.
        foreach (Hero h in ControllableCharacters)
        {
            h.OnTurnPrompt += () => ToggleToHero(h);
        }

        playerCanvas.InitializeCanvas(this, controllableCharacters);
        PlayerCamera.Initialize(this);
        
        
        ToggleToHero(0);
        
        im.HideAll();

        mousePosAction = _input.Player.Point;
        mouseDragAction = _input.Player.Click;
        midClickAction = _input.Player.MidClick;

        DuelManager.Instance.OnDeclareWin += (winningTeam) =>
        {
            SetEnabled(false);
            playerCanvas.PlayEndScreen(winningTeam == AssignedCharacter.TeamID);
        };

        _input.Player.Click.started += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = _input.Player.Point.ReadValue<Vector2>(); 
            currActionInput?.OnMouseDown(pos);
        };

        // Mouse Up
        _input.Player.Click.canceled += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = _input.Player.Point.ReadValue<Vector2>();
            currActionInput?.OnMouseUp(pos);
            
        };

        _input.Player.AltClick.started += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = _input.Player.Point.ReadValue<Vector2>();  
            currActionInput?.OnAltDown(pos);
        };

        _input.Player.AltClick.canceled += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = _input.Player.Point.ReadValue<Vector2>();
            currActionInput?.OnAltUp(pos);
        };

        _input.Player.X.started += _ =>
        {
            UndoRemoveAction();
        };

        _input.Player.MidClick.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = _input.Player.Point.ReadValue<Vector2>(); 
            PlayerCamera.HandleMouseDown(pos);
        };
        
        _input.Player.Horizontal.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = _input.Player.Point.ReadValue<Vector2>(); 
            PlayerCamera.HandleMouseDown(pos);
        };
        // Mouse Move
        _input.Player.Point.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            
            if (DuelManager.Instance.CurrentState != DuelManager.State.Resolve) {}
                Vector2 pos = ctx.ReadValue<Vector2>();
                ITargetable t = RaycastTargetable(pos);

                //Debug.Log(t);
                
                if (t != null) {
                    if (t is Actor actor)
                    {
                        playerCanvas.MouseHighlight(actor);
                    }
                } 
                else
                {
                    playerCanvas.MouseHighlight(null);
                }

            if (midClickAction.IsPressed())
            {
                PlayerCamera.HandleMouseMove(pos);
            } 
            else
            {
                currActionInput?.OnMouseMove(pos);
            }
        };
        
        _input.Player.Zoom.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            Vector2 zoomAmount = ctx.ReadValue<Vector2>();
            PlayerCamera.HandleZoom(zoomAmount.y);
        };
    }

    public void UndoRemoveAction()
    {
        if (currActionInput != null && currActionInput is IUndoableInput undo && undo.canUndo)
        {
            Debug.Log("UNDO");
            undo.Undo(); 
        } 
        else
        {
            if (AssignedCharacter.DecisionState == DecisionState.Acting)
            {
                Debug.Log("Action Refunded");
                if (AssignedCharacter.DeclaredActions.Count == 0) return;
                AssignedCharacter.RefundAction(AssignedCharacter.DeclaredActions.Count - 1);
                im.HideAll();
                SetUpInput();    
            } 
            else if (AssignedCharacter.DecisionState == DecisionState.Reacting)
            {
                if (AssignedCharacter.DeclaredReactions.Count == 0) return;
                Reaction removed = AssignedCharacter.RefundReaction();
                playerCanvas.ReactionCanvas.Select(removed.AffectedHitBits[0]);
                currActionInput?.HideIndicators();
                currActionInput = null;
            }
        }
    }

    public void ApplySceneRenderer(ScriptableRendererData sceneRenderer)
    {
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline == null || sceneRenderer == null) return;

        var renderers = pipeline.rendererDataList;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != sceneRenderer) continue;

            PlayerCamera.main.GetUniversalAdditionalCameraData().SetRenderer(i);
            return;
        }

        Debug.LogError($"{sceneRenderer.name} is not in the active URP asset.", this);
    }

    public System.Action<Hero> OnHeroChange;
    public void ToggleToNextHero()
    {
        int i = controllableCharacters.IndexOf(AssignedCharacter);
        i++;
        if (i >= controllableCharacters.Count)
        {
            i = 0;
        }
        ToggleToHero(i);
    }
    public void ToggleToPrevioustHero()
    {
        int i = controllableCharacters.IndexOf(AssignedCharacter);
        i--;
        if (i < 0)
        {
            i = controllableCharacters.Count - 1;
        }
        ToggleToHero(i);
    }
    
    
    public void ToggleToHero(int ind)
    {
        if (ind > controllableCharacters.Count) return;
        ToggleToHero(controllableCharacters[ind]);
    }

    public void ToggleToHero(Hero h)
    {
        AssignedCharacter = h;
        OnHeroChange?.Invoke(h);
        CancelAction();
    }

    
    // Update is called once per frame
    void Update()
    {
        isPointerOverGameObject = EventSystem.current.IsPointerOverGameObject();

        float horizontal = _input.Player.Horizontal.ReadValue<float>();
        float vertical = _input.Player.Vertical.ReadValue<float>();

        PlayerCamera.HandleCameraMove(new Vector2(horizontal, vertical));
    }

    public void SetPCInputMode(int i)
    {
        pcInputMode = (PCInputMode) i;
    }
    public void CommitReactions()
    {
        if (AssignedCharacter == null || AssignedCharacter.DecisionState != DecisionState.Reacting)
            return;
        NetworkSession session = NetworkSession.Instance;
        if (session != null && session.IsConnected)
        {
            if (!session.SubmitReactionLock(AssignedCharacter)) return;
            if (!session.IsHost) AssignedCharacter.WaitForReactionAcceptance();
        }
        else
        {
            DuelManager.Instance.LockInReaction(AssignedCharacter);
        }
        im.HideAll();
        im.ResetAll();
    }
    
    public void SetEnabledDebug(bool b)
    {
        if (b
            && NetworkSession.Instance != null
            && NetworkSession.Instance.IsConnected
            && (DuelManager.Instance == null || !DuelManager.Instance.LocalDebugMode)
            && (AssignedCharacter == null
                || !AssignedCharacter.DuelID.HasValue
                || !NetworkSession.Instance.IsLocalCharacter((int)AssignedCharacter.DuelID)))
        {
            b = false;
        }

        SetEnabled(b);
        SetViewEnabled(b);
    }

    public void SetViewEnabled(bool b)
    {
        playerCanvas.GetComponent<Canvas>().enabled = b;
        PlayerCamera.gameObject.SetActive(b);
    }

    public void SetEnabled(bool b)
    {
        if (b)
        {
            _input.Enable();
        } 
        else
        {
            _input.Disable();
        }
        im.gameObject.SetActive(b);
    }

    public void OnAbilityPressed(SimpleAction a)
    {
        BagService.SetLocked(true);
        
        currActionInput = a.GetInputHandler();
        im.HideAll();
        SetUpInput();
        currActionInput.FirstInitialize();
        playerCanvas.HeroSpecificUI.OpenCancelButton();
    }

    private void SetUpInput()
    {
        currActionInput?.SetController(this);
        currActionInput.InitializeInput();
        InitializeWorldText();
    }

    private void InitializeWorldText()
    {
        if (currActionInput is not IWorldTextProvider provider || provider.WorldText == null)
        {
            Indicators.Hide("ActionValue");
            return;
        }

        Indicators.ShowWorldText(
            "ActionValue",
            provider,
            this);
    }

    public void DefaultInitializeInput(SimpleAction action)
    {
        Indicators.ShowRadius(
            "Default",
            AssignedCharacter.ghost.BoardPosition,
            action.TargetRange);
    }

    public void OnAbilityPressed(int id)
    {
        OnAbilityPressed(AssignedCharacter.GetBasicAction(id));
    }

    public void SetCurrReactingTo(IHitBit hb)
    {
        currReactingTo = hb;
    }

    public void OnReactionPressed(Reaction reaction)
    {
        if (AssignedCharacter.DecisionState != DecisionState.Reacting) return;
        AddReaction(reaction);
        playerCanvas.ReactionCanvas.SelectNextNotReacted();
    }

    public void AddReaction(Reaction reaction)
    {
        AssignedCharacter.DeclareReaction(currReactingTo, reaction, out currReaction);
        if (currReaction is IHandlesInput h)
        {
            currActionInput = h.GetInputHandler();
            currActionInput?.SetController(this);
        }
    }
    public void EndTurn()
    {
        if (AssignedCharacter.DeclaredActions.Count > 0)
        {
            PlayerCamera.transform.SetParent(this.transform, worldPositionStays: false);
            AssignedCharacter.SendTurnToDM();
            HandleFinishAction();
        }
        else
        {
            Debug.Log("Please consume at least 1 Action Count");
        }
    }

    public void HandleFinishAction() //Cancel input, done with reaction input, ends turn, etc.
    {
        currActionInput?.HideIndicators();
        im.Hide("ActionValue");
        currActionInput = null;
        InputPrompts.Hide();
    }

    // public void DeselectSelectableButtonGroupInChild(GameObject parent)
    // {
    //     SelectableButtonGroup group = parent.GetComponentInChildren<SelectableButtonGroup>();
    //     group.Select(null);
    // }
    
    public void CancelAction()
    {
        currActionInput?.HideIndicators();
        im.Hide("ActionValue");
        currActionInput = null;
        BagService.SetLocked(true);
        InputPrompts.Hide();
    }

    public void AddAction(SimpleAction action)
    {
        Hero hero = AssignedCharacter;
        if (hero.TryDeclareAction(action, out ActionFailure failure)) return;

        if (action is WeaponAction weaponAction &&
            (failure == ActionFailure.WeaponNotEquipped || failure == ActionFailure.InsufficientHands))
        {
            ShowWeaponSwapQuery(hero, weaponAction.Weapon, action);
        }
    }

    private void ShowWeaponSwapQuery(Hero hero, IWeapon weapon, SimpleAction actionAfter)
    {
        QueryOptionHandler.SetPrompt("Weapon not equipped. Swap to this weapon with Bag Action?");
        QueryOptionHandler.SetQueryOptions(
            new QueryOption { Name = "Yes", action = () => AddWeaponSwap(hero, weapon, actionAfter) },
            new QueryOption { Name = "No" });
        QueryOptionHandler.OpenQuery();
    }

    private void AddWeaponSwap(Hero hero, IWeapon weapon, SimpleAction actionAfter)
    {
        if (!ReferenceEquals(hero, AssignedCharacter) ||
            hero.DecisionState != DecisionState.Acting ||
            weapon == null ||
            !hero.Inventory.Contains(weapon)) return;

        int requiredHands = weapon.RequiredHands;
        if (requiredHands > hero.HandSize || requiredHands > weapon.MaxHands)
        {
            hero.HandleOnMessage("Not enough hands to equip this weapon.");
            return;
        }

        Dictionary<IWeapon, int> hands = new Dictionary<IWeapon, int>();
        foreach (IWeapon inventoryWeapon in hero.Inventory)
        {
            if (inventoryWeapon == null) continue;
            hands[inventoryWeapon] = hero.ghost.CurrentState.Hands.TryGetValue(inventoryWeapon, out int count)
                ? count : 0;
        }

        hands[weapon] = requiredHands;
        int excess = hands.Values.Sum() - hero.HandSize;
        foreach (IWeapon inventoryWeapon in hero.Inventory)
        {
            if (excess <= 0) break;
            if (inventoryWeapon == null || ReferenceEquals(inventoryWeapon, weapon)) continue;
            int released = Math.Min(hands[inventoryWeapon], excess);
            hands[inventoryWeapon] -= released;
            excess -= released;
        }

        if (excess > 0 || !hero.IsLegalBagRearrangement(hands)) return;

        BagAction bagAction = new BagAction(hero);
        bagAction.SetFinalBagSetUp(hands);
        ActionFailure af;
        hero.TryDeclareAction(bagAction, out af);
        if (af == ActionFailure.None)
        {
            hero.TryDeclareAction(actionAfter, out _);
        }
        
    }

    public Vector2Int RayCastCardinalDirection(Vector2 pos, Vector3 center)
    {
        Ray ray = PlayerCamera.main.ScreenPointToRay(pos);
        Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);
        float distance;
        
        if (plane.Raycast(ray, out distance))
        {
            Vector3 worldDirection = ray.GetPoint(distance) - center;
            Vector2Int direction = ToCardinalDirection(new Vector2(worldDirection.x, worldDirection.z));
            return direction;
        }
        return Vector2Int.zero;
    }

    public Vector2Int RayCastAxialDirection(Vector2 pos, Vector3 center)
    {
        Ray ray = PlayerCamera.main.ScreenPointToRay(pos);
        Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);

        if (plane.Raycast(ray, out float distance))
        {
            Vector3 worldDirection = ray.GetPoint(distance) - center;
            return ToAxialDirection(new Vector2(worldDirection.x, worldDirection.z));
        }

        return Vector2Int.zero;
    }

    public Vector2Int RayCastAxialOffDirection(Vector2 pos, Vector3 center)
    {
        Ray ray = PlayerCamera.main.ScreenPointToRay(pos);
        Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);

        if (plane.Raycast(ray, out float distance))
        {
            Vector3 worldDirection = ray.GetPoint(distance) - center;
            return ToAxialOffDirection(new Vector2(worldDirection.x, worldDirection.z));
        }

        return Vector2Int.zero;
    }

    private Vector2Int ToAxialDirection(Vector2 worldDir)
    {
        if (worldDir.sqrMagnitude < 0.0001f)
            return Vector2Int.zero;

        worldDir.Normalize();

        Vector2Int bestDir = Vector2Int.zero;
        float bestDot = float.NegativeInfinity;

        foreach (Vector2Int axialDir in BattleField.AxialDirections)
        {
            Vector2 worldAxialDir = BattleField.Instance.AxialToWorldDirection(axialDir).normalized;
            float dot = Vector2.Dot(worldDir, worldAxialDir);

            if (dot > bestDot)
            {
                bestDot = dot;
                bestDir = axialDir;
            }
        }

        return bestDir;
    }

    private Vector2Int ToAxialOffDirection(Vector2 worldDir)
    {
        if (worldDir.sqrMagnitude < 0.0001f)
            return Vector2Int.zero;

        worldDir.Normalize();

        const float rotationDegrees = 30f;
        float sin = Mathf.Sin(rotationDegrees * Mathf.Deg2Rad);
        float cos = Mathf.Cos(rotationDegrees * Mathf.Deg2Rad);

        Vector2Int bestDir = Vector2Int.zero;
        float bestDot = float.NegativeInfinity;

        foreach (Vector2Int axialDir in BattleField.AxialDirections)
        {
            Vector2 worldAxialDir = BattleField.Instance.AxialToWorldDirection(axialDir);
            Vector2 rotatedAxialDir = new Vector2(
                worldAxialDir.x * cos - worldAxialDir.y * sin,
                worldAxialDir.x * sin + worldAxialDir.y * cos).normalized;

            float dot = Vector2.Dot(worldDir, rotatedAxialDir);

            if (dot > bestDot)
            {
                bestDot = dot;
                bestDir = axialDir;
            }
        }

        return bestDir;
    }

    
    
    public ITargetable RaycastTargetable(Vector2 mousePos)
    {
        Ray ray = PlayerCamera.main.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Targetable))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            return t;
        }
        return null;
    }

    public ITargetable RaycastEnemy(Vector2 mousePos)
    {
        Ray ray = PlayerCamera.main.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Targetable))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            if (t is Actor c)
            {
                if (c.TeamID != AssignedCharacter.TeamID)
                {
                    return c;
                }
            } else if (t is Summon s)
            {
                if (s.Owner.TeamID != AssignedCharacter.TeamID)
                {
                    return t;
                }
            }
        }
        return null;
    }

    public ITargetable RaycastAlly(Vector2 mousePos, bool includeSelf = false)
    {
        Ray ray = PlayerCamera.main.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Targetable))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            if (t is Actor c)
            {
                if (c.TeamID == AssignedCharacter.TeamID &&
                    (includeSelf || c != AssignedCharacter))
                {
                    return c;
                }
            } else if (t is Summon s)
            {
                if (s.Owner.TeamID == AssignedCharacter.TeamID)
                {
                    return t;
                }
            }
        }
        return null;
    }

    public Space RaycastSpace(Vector2 mousePos)
    {
        Ray ray = PlayerCamera.main.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Ground))
        {
            GameObject hitObject = hit.collider.gameObject;
            return hitObject.transform.parent.GetComponent<Space>();
        }
        return null;
    }


    public static Vector2Int ToCardinalDirection(Vector2 input)
    {
        if (Mathf.Abs(input.x) > Mathf.Abs(input.y))
        {
            return input.x > 0 ? new Vector2Int(0, 1) : new Vector2Int(0, -1);
        }
        else
        {
            return input.y > 0 ? new Vector2Int(1, 0) : new Vector2Int(-1, 0);
        }
    }

}
   

public enum PCInputMode
{
    Weapon1,
    Weapon2,
    Basic,
    SoulFlare,
    Bag,
}

