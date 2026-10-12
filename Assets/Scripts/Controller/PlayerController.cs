using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Hero AssignedCharacter;
    [SerializeField] private PlayerCanvas playerCanvas;
    public PlayerCanvas PlayerCanvas => playerCanvas;
    private Reaction currReaction;
    private IHitBit currReactingTo;
    [SerializeField] private PlayerAlerts alertManager;
    public CameraWrapper PlayerCamera;
    [SerializeField] private Camera UIcamera;
    public IndicatorManager im;
    public PCInputMode pcInputMode {get; private set;}
    private PlayerInput input;
    private IInputHandler currActionInput;
    public InputAction mousePosAction;
    private InputAction mouseDragAction;
    private InputAction midClickAction;
    private InputAction shiftAction;
    void Awake()
    {
        input = new PlayerInput();
    }

    private bool isPointerOverGameObject;
    private bool isControllingCamera;

    public SelectableButtonGroup currentMenusButtonGroup;
    
    public void InitializeController()
    {
        playerCanvas.InitializeCanvas();
        PlayerCamera.Initialize(this);

        im.HideAll();


        mousePosAction = input.Player.Point;
        mouseDragAction = input.Player.Click;
        midClickAction = input.Player.MidClick;
        shiftAction = input.Player.Camera;

        DuelManager.Instance.OnDeclareWin += (winningTeam) =>
        {
            SetEnabled(false);
            playerCanvas.PlayEndScreen(winningTeam == AssignedCharacter.TeamID);
        };

        input.Player.Click.started += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = input.Player.Point.ReadValue<Vector2>(); 
            currActionInput?.OnMouseDown(pos);
        };

        // Mouse Up
        input.Player.Click.canceled += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = input.Player.Point.ReadValue<Vector2>();
            currActionInput?.OnMouseUp(pos);
            
        };

        input.Player.AltClick.started += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = input.Player.Point.ReadValue<Vector2>();  
            currActionInput?.OnAltDown(pos);
        };

        input.Player.AltClick.canceled += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = input.Player.Point.ReadValue<Vector2>();
            currActionInput?.OnAltUp(pos);
        };

        input.Player.Weapon1.canceled += _ =>
        {
            playerCanvas.menuButtonGroup.Select(1);
        };

        input.Player.Weapon2.canceled += _ =>
        {
            playerCanvas.menuButtonGroup.Select(2);
        };

        input.Player.Basic.canceled += _ =>
        {
            playerCanvas.menuButtonGroup.Select(0);
        };

        input.Player.Bag.canceled += _ =>
        {
            playerCanvas.menuButtonGroup.Select(3);
        };

        input.Player.X.started += _ =>
        {
            if (currActionInput != null && currActionInput is IUndoableInput undo && undo.canUndo)
            {
                Debug.Log("UNDO");
                undo.Undo(); 
            } 
            else
            {
                if (AssignedCharacter.CurrState == PCState.Acting)
                {
                    Debug.Log("Action Refunded");
                    if (AssignedCharacter.DeclaredTurn.Count == 0) return;
                    AssignedCharacter.RefundAction(AssignedCharacter.DeclaredTurn.Count - 1);
                    im.HideAll();
                    SetUpInput();    
                } 
                else if (AssignedCharacter.CurrState == PCState.Reacting)
                {
                    if (AssignedCharacter.DeclaredReactions.Count == 0) return;
                    Reaction removed = AssignedCharacter.RefundReaction();
                    playerCanvas.ReactionCanvas.Select(removed.AffectedHitBits[0]);
                    currActionInput?.HideIndicators();
                    currActionInput = null;
                }
                
            }
        };

        input.Player.MidClick.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = input.Player.Point.ReadValue<Vector2>(); 
            PlayerCamera.HandleMouseDown(pos);
        };

        // Mouse Move
        input.Player.Point.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            
            if (DuelManager.Instance.CurrentState != DuelManager.State.Resolve) {}
                Vector2 pos = ctx.ReadValue<Vector2>();
                ITargetable t = RaycastTargetable(pos);

                //Debug.Log(t);
                
                if (t != null) {
                    if (t is Actor actor)
                    {
                        playerCanvas.Highlight(actor);
                    }
                } 
                else
                {
                    playerCanvas.Highlight(null);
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
        
        input.Player.Camera.started += _ =>
        {
            isControllingCamera = !isControllingCamera;
        };

        input.Player.Zoom.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            Vector2 zoomAmount = ctx.ReadValue<Vector2>();
            PlayerCamera.HandleZoom(zoomAmount.y);
        };

        input.Player.Skill1.performed += _ =>
        {
            currentMenusButtonGroup.Select(0);
        };

        input.Player.Skill2.performed += _ =>
        {
            currentMenusButtonGroup.Select(1);
        };
        
        input.Player.Skill3.performed += _ =>
        {
            currentMenusButtonGroup.Select(2);
        };

        input.Player.Skill4.performed += _ =>
        {
            currentMenusButtonGroup.Select(3);
        };

        input.Player.Skill5.performed += _ =>
        {
            currentMenusButtonGroup.Select(4);
        };

        input.Player.Skill6.performed += _ =>
        {
            currentMenusButtonGroup.Select(5);
        };
    }
    // Update is called once per frame
    void Update()
    {
        isPointerOverGameObject = EventSystem.current.IsPointerOverGameObject();
        if (Input.GetKeyUp(KeyCode.U))
        {
            SetPlayerUIActive(!playerUIopen);
        }

        if (Input.GetKeyUp(KeyCode.L))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    public void SetCurrentButtonGroup(SelectableButtonGroup sbg)
    {
        currentMenusButtonGroup = sbg;
    }

    public void SearchChildForButtonGroup(GameObject g)
    {
        WeaponButtonsMenu wbm = g.GetComponentInChildren<WeaponButtonsMenu>();
        currentMenusButtonGroup = wbm.buttonGroupActions;
    }
    
    public void SetPCInputMode(int i)
    {
        pcInputMode = (PCInputMode) i;
    }
    public void PlayerLocksInReaction()
    {
        if (NetworkSession.Instance != null && NetworkSession.Instance.IsConnected && !NetworkSession.Instance.IsHost)
        {
            NetworkSession.Instance.SubmitReactions(AssignedCharacter);
            im.HideAll();
            im.ResetAll();
            return;
        }
        DuelManager.Instance.LockInReaction(AssignedCharacter);
        AssignedCharacter.EndReactionDeclaration();
        im.HideAll();
        im.ResetAll();
    }

    public void StartNetworkReactionCountdown(int timerMs)
    {
        if (reactionCountdown != null) StopCoroutine(reactionCountdown);
        reactionCountdown = StartCoroutine(NetworkReactionCountdown(timerMs));
    }

    private Coroutine reactionCountdown;
    private IEnumerator NetworkReactionCountdown(int timerMs)
    {
        float remaining = timerMs / 1000f;
        while (remaining > 0f && AssignedCharacter.CurrState == PCState.Reacting)
        {
            alertManager.WriteAlert($"REACTION: {Mathf.CeilToInt(remaining)}");
            remaining -= Time.unscaledDeltaTime;
            yield return null;
        }
        alertManager.ClosesAlert();
        reactionCountdown = null;
    }
    
    public void SetEnabledDebug(bool b)
    {
        if (b
            && NetworkSession.Instance != null
            && NetworkSession.Instance.IsConnected
            && (AssignedCharacter == null
                || !AssignedCharacter.DuelID.HasValue
                || !NetworkSession.Instance.IsLocalCharacter((int)AssignedCharacter.DuelID)))
        {
            b = false;
        }

        SetEnabled(b);
        playerCanvas.GetComponent<Canvas>().enabled = b;
        PlayerCamera.gameObject.SetActive(b);
    }

    public void SetEnabled(bool b)
    {
        if (b)
        {
            input.Enable();
        } 
        else
        {
            input.Disable();
        }
        im.gameObject.SetActive(b);
    }

    public void OnAbilityPressed(SimpleAction a)
    {
        currActionInput = a.GetInputHandler();
        im.HideAll();
        SetUpInput();
        currActionInput.FirstInitialize();
        playerCanvas.cancelButton.Open();
    }

    private void SetUpInput()
    {
        currActionInput?.SetController(this);
        currActionInput.InitializeInput();
    }

    public void DefaultInitializeInput(SimpleAction action)
    {
        HexPlaneIndicator defaultIndicator = (HexPlaneIndicator) im.GetIndicatorOfType("Default", IndicatorType.HexPlane);
        defaultIndicator.Reset();  
        defaultIndicator.IndicateRadius(AssignedCharacter.ghost.BoardPosition, action.TargetRange);
        defaultIndicator.Show();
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
        AssignedCharacter.DeclareReaction(currReactingTo, reaction, out currReaction);
        playerCanvas.ReactionCanvas.SelectNextNotReacted();
        if (currReaction is IHandlesInput h)
        {
            currActionInput = h.GetInputHandler();
            currActionInput?.SetController(this);
        }
    }
    public void EndTurn()
    {
        if (AssignedCharacter.DeclaredTurn.Count > 0)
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
        currActionInput = null;
        playerCanvas.inputInfo.Close();
    }

    public void DeselectSelectableButtonGroupInChild(GameObject parent)
    {
        SelectableButtonGroup group = parent.GetComponentInChildren<SelectableButtonGroup>();
        group.Select(null);
    }

    public void PlayerLocksInHovered()
    {
        if (AssignedCharacter.CurrState == PCState.Acting)
        {
        }
        else if (AssignedCharacter.CurrState == PCState.Reacting)
        {
            currActionInput = null;
            im.HideAll();
        }
    }

    public void AddAction(SimpleAction action)
    {
        AssignedCharacter.DeclareAction(action);
    }

    private bool playerUIopen = true;
    public void SetPlayerUIActive(bool b)
    {
        playerCanvas.gameObject.SetActive(b);
        playerUIopen = b;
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

    public ITargetable RaycastAlly(Vector2 mousePos)
    {
        Ray ray = PlayerCamera.main.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Targetable))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            if (t is Actor c)
            {
                if (c.TeamID == AssignedCharacter.TeamID)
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

