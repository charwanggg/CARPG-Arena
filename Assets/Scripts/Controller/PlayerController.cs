using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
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
    private IReaction currReaction;
    private IHitBit currReactingTo;
    [SerializeField] private PlayerAlerts alertManager;
    [SerializeField] private CameraWrapper playerCamera;
    [SerializeField] private Camera UIcamera;
    [SerializeField] private GameObject abilityConfirmCanvas;
    public IndicatorManager im;
    public Ghost ghost { get; private set; }
    public PCInputMode pcInputMode {get; private set;}
    private PlayerInput input;
    private IInputHandler currActionInput;
    void Awake()
    {
        input = new PlayerInput();
    }

    private bool isPointerOverGameObject;
    public void InitializeController()
    {
        playerCanvas.InitializeCanvas();
        playerCamera.Initialize(AssignedCharacter);
        AssignedCharacter.OnHoverAction += (a) => {
            currActionInput = a?.GetInputHandler();
            currActionInput?.SetController(this);
        };
        im.HideAll();
        ghost = AssignedCharacter.ghost;

        input.Player.Click.started += _ =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = input.Player.Point.ReadValue<Vector2>();  
            currActionInput?.OnMouseDown(pos);
        };

        // Mouse Up
        input.Player.Click.canceled += _ =>
        {
            // inputTemp.OnMouseUp(input.Player.Point.ReadValue<Vector2>());
            // PrimaryAction();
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
                Debug.Log("Action Refunded");
                AssignedCharacter.RefundAction(AssignedCharacter.DeclaredTurn.Count - 1);
                AssignedCharacter.HoverAction(AssignedCharacter.HoveredAction.Copy());
            }
        };

        // Mouse Move
        input.Player.Point.performed += ctx =>
        {
            if (isPointerOverGameObject) return;
            Vector2 pos = ctx.ReadValue<Vector2>();
            currActionInput?.OnMouseMove(pos);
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
        SquareIndicator RangeIndicator = (SquareIndicator) im.GetIndicatorOfType("Range", IndicatorType.Square);

        RangeIndicator.IndicateSquare(BattleField.BoardToWorldSpace(ghost.BoardPosition), new Vector3(currAction.TargetRange * 2 + 1, 0, currAction.TargetRange * 2 + 1));
        RangeIndicator.SetColor(IndicatorColor.Orange);
        RangeIndicator.gameObject.GetComponentInChildren<Renderer>().material.SetFloat("_FadeStart", 0.3f);
        RangeIndicator.Show();
    }
    
    public void PlayerLocksInReaction()
    {
        DuelManager.Instance.LockInReaction(AssignedCharacter);
        AssignedCharacter.EndReactionDeclaration();
        im.HideAll();
        im.ResetAll();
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
            if (t is ICharacter c)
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
            if (t is ICharacter c)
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
            return hitObject.GetComponent<Space>();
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

    public void SetEnabled(bool b)
    {
        isEnabled = b;
        if (b) {input.Enable();} else {input.Disable();}

        playerCanvas.GetComponent<Canvas>().enabled = b;
        playerCamera.gameObject.SetActive(b);
    }

    public void OnUseAction()
    {
        
    }

    public void OnAbilityPressed(IAction a)
    {
        AssignedCharacter.HoverAction(a);
        if (currAction != null)
        {
            //playerCanvas.rightHand.Hide();
            //abilityConfirmCanvas.SetActive(true);
            if (currAction is ICustomUI)
            {
                ((ICustomUI)currAction).OnOpenUI(playerCamera.main);
            }
            if (currAction is Movement m)
            {
                playerCamera.SetRange(m.spacesLeft);
                playerCamera.GoToView(CameraView.TopRight);
            }
            else
            {
                playerCamera.SetRange(currAction.TargetRange);
                playerCamera.GoToView(CameraView.TopRight);
                //playerCamera.SetRange(currAction)
            }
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

    public void OnReactionPressed(IReaction reaction)
    {
        currReaction = reaction;
        Debug.Log("Reaction: " + reaction);
        AssignedCharacter.DeclareReaction(currReactingTo, reaction);
        if (currReaction is IHandlesInput)
        {
            playerCanvas.RightHand.Hide();
            abilityConfirmCanvas.SetActive(true);
            if (currReaction is Movement m)
            {
                ghost.SetMovement((Movement)currReaction);
                playerCamera.SetRange(m.spacesLeft);
                playerCamera.GoToView(CameraView.TopRight);
            }
        }
    }
    public void OnReactionPressed(int id)
    {
        currReaction = AssignedCharacter.DeclareReaction(currReactingTo, id);
        if (currReaction is IHandlesInput)
        {
            playerCanvas.RightHand.Hide();
            abilityConfirmCanvas.SetActive(true);
            if (currReaction is Movement m)
            {
                ghost.SetMovement((Movement)currReaction);
                playerCamera.SetRange(m.spacesLeft);
                playerCamera.GoToView(CameraView.TopRight);
            }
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
            playerCanvas.RightHand.ToggleTo(-1);
            abilityConfirmCanvas.SetActive(false);
            playerCamera.Reset();
        }
        else
        {
            Debug.Log("Please consume at least 1 Action Count");
        }
    }

    public void CancelHoveredAction()
    {
        playerCamera.BackToPrev();
        AssignedCharacter.CancelHoverAction();
        playerCanvas.RightHand.Reopen();
        abilityConfirmCanvas.SetActive(false);
        if (currAction is ICustomUI)
        {
            ((ICustomUI)currAction).OnCloseUI(playerCamera.main);
        }
        im.HideAll();
        im.ResetAll();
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
                playerCanvas.RightHand.Reopen();
                abilityConfirmCanvas.SetActive(false);
                if (currAction is ICustomUI)
                {
                    ((ICustomUI)currAction).OnCloseUI(playerCamera.main);
                }
                currReaction = null;
            }
        }
    }

    private bool LeftClicked()
    {
        if (Input.GetMouseButtonUp(0))
        {
            return !EventSystem.current.IsPointerOverGameObject();
        }
        return false;
    }    

    private bool playerUIopen = true;
    public void SetPlayerUIActive(bool b)
    {
        playerCanvas.gameObject.SetActive(b);
        playerUIopen = b;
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
