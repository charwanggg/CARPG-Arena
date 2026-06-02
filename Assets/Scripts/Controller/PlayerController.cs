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
    private ITargetable currTarget;
    [SerializeField] private PlayerCanvas playerCanvas;
    public PlayerCanvas PlayerCanvas => playerCanvas;
    [SerializeField] private bool isEnabled;
    private IAction currAction => AssignedCharacter.HoveredAction;
    private Reaction currReaction;
    private IHitBit currReactingTo;
    [SerializeField] private PlayerAlerts alertManager;
    [SerializeField] private CameraWrapper playerCamera;
    [SerializeField] private Camera UIcamera;
    public IndicatorManager im;
    public Ghost ghost { get; private set; }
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
    private IActor highlighted;
    public void InitializeController()
    {
        playerCanvas.InitializeCanvas();
        playerCamera.Initialize(AssignedCharacter);
        AssignedCharacter.OnHoverAction += (a) => {
            im.HideAll();
            a.InitializeInput(this);
            currActionInput = a?.GetInputHandler();
            currActionInput?.SetController(this);
        };
        im.HideAll();
        ghost = AssignedCharacter.ghost;

        mousePosAction = input.Player.Point;
        mouseDragAction = input.Player.Click;
        midClickAction = input.Player.MidClick;
        shiftAction = input.Player.Camera;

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
                    AssignedCharacter.HoverAction(AssignedCharacter.HoveredAction.Copy());
                    if (currAction != null)
                    {    
                        currAction.InitializeInput(this);
                    }       
                } 
                else if (AssignedCharacter.CurrState == PCState.Reacting)
                {
                    AssignedCharacter.RefundReaction();
                }
                
            }
        };

        input.Player.MidClick.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = input.Player.Point.ReadValue<Vector2>(); 
            playerCamera.HandleMouseDown(pos);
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
                    if (t is IActor actor)
                    {
                        if (actor != highlighted)
                        {
                            if (highlighted != null)
                            {
                                highlighted.Highlight(false);
                                highlighted = null;
                            }
                            actor.Highlight(true);
                            highlighted = actor;
                        }
                        
                    }
                } 
                else
                {
                    if (highlighted != null)
                    {
                        highlighted.Highlight(false);
                        highlighted = null;
                    }
                }

            if (midClickAction.IsPressed())
            {
                playerCamera.HandleMouseMove(pos);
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
            Vector2 zoomAmount = ctx.ReadValue<Vector2>();
            playerCamera.HandleZoom(zoomAmount.y);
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
    
    public void SetPCInputMode(int i)
    {
        pcInputMode = (PCInputMode) i;
    }
    public void DefaultInitializeInput(IAction action)
    {
        HexPlaneIndicator defaultIndicator = (HexPlaneIndicator) im.GetIndicatorOfType("Default", IndicatorType.HexPlane);
        defaultIndicator.Reset();  
        defaultIndicator.IndicateRadius(AssignedCharacter.ghost.BoardPosition, action.TargetRange);
        defaultIndicator.Show();
    }
    
    public void PlayerLocksInReaction()
    {
        DuelManager.Instance.LockInReaction(AssignedCharacter);
        AssignedCharacter.EndReactionDeclaration();
        im.HideAll();
        im.ResetAll();
    }

    
    public void SetEnabled(bool b)
    {
        isEnabled = b;
        if (b) {input.Enable();} else {input.Disable();}

        playerCanvas.GetComponent<Canvas>().enabled = b;
        playerCamera.gameObject.SetActive(b);
        im.gameObject.SetActive(b);
    }

    public void OnAbilityPressed(IAction a)
    {
        im.HideAll();
        AssignedCharacter.HoverAction(a);
        if (currAction != null)
        {    
            currAction.InitializeInput(this);
        }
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
        currReaction = reaction;
        Debug.Log("Reaction: " + reaction);
        AssignedCharacter.DeclareReaction(currReactingTo, reaction);
        if (currReaction is IHandlesInput h)
        {
            currActionInput = h.GetInputHandler();
            currActionInput?.SetController(this);
        }
    }

    public void OnMovePressed()
    {
        OnAbilityPressed(0);
    }

    public void OnSprintPressed()
    {
        OnAbilityPressed(1);
    }

    public void EndTurn()
    {
        if (AssignedCharacter.DeclaredTurn.Count > 0)
        {
            playerCamera.transform.SetParent(this.transform, worldPositionStays: false);
            AssignedCharacter.SendTurnToDM();
            im.HideAll();
        }
        else
        {
            Debug.Log("Please consume at least 1 Action Count");
        }
    }

    public void CancelHoveredAction()
    {
        AssignedCharacter.CancelHoverAction();
        if (currAction is ICustomUI)
        {
            ((ICustomUI)currAction).OnCloseUI(playerCamera.main);
        }
        im.HideAll();
        im.ResetAll();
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
            if (currAction.isInputComplete)
            {
                AssignedCharacter.LockInHoveredAction();
            }
        }
        else if (AssignedCharacter.CurrState == PCState.Reacting)
        {
            if ((currReaction is IHandlesInput && ((IHandlesInput)currReaction).isInputComplete) ||
            !(currAction is IHandlesInput))
            {
                // if (currAction is ICustomUI)
                // {
                //     ((ICustomUI)currAction).OnCloseUI(playerCamera.main);
                // }
                
            }
            currActionInput = null;
            im.HideAll();
        }
    }

    private bool playerUIopen = true;
    public void SetPlayerUIActive(bool b)
    {
        playerCanvas.gameObject.SetActive(b);
        playerUIopen = b;
    }

    public Vector2Int RayCastCardinalDirection(Vector2 pos, Vector3 center)
    {
        Ray ray = playerCamera.main.ScreenPointToRay(pos);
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
        Ray ray = playerCamera.main.ScreenPointToRay(pos);
        Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);

        if (plane.Raycast(ray, out float distance))
        {
            Vector3 worldDirection = ray.GetPoint(distance) - center;
            return ToAxialDirection(new Vector2(worldDirection.x, worldDirection.z));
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

    
    
    public ITargetable RaycastTargetable(Vector2 mousePos)
    {
        Ray ray = playerCamera.main.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            return t;
        }
        return null;
    }
    public ITargetable RaycastEnemy(Vector2 mousePos)
    {
        Ray ray = playerCamera.main.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            if (t is IActor c)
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
        Ray ray = playerCamera.main.ScreenPointToRay(mousePos);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            if (t is IActor c)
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
        Ray ray = playerCamera.main.ScreenPointToRay(mousePos);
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
