using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Hero AssignedCharacter;
    private ITargetable currTarget;
    [SerializeField] private PlayerCanvas playerCanvas;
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

    public void InitializeController()
    {
        playerCanvas.InitializeCanvas();
        playerCamera.Initialize(AssignedCharacter);
        im.HideAll();
        ghost = AssignedCharacter.ghost;
    }
    // Update is called once per frame
    void Update()
    {
        if (isEnabled)
        {
            if (AssignedCharacter.CurrState == PCState.Acting)
            {
                if (currAction != null) currAction.HandleInput(this);
                else HandleTurnInput();
            }
            else if (AssignedCharacter.CurrState == PCState.Reacting)
            {
                if (currReaction is IHandlesInput) ((IHandlesInput)currReaction).HandleInput(this);
                else HandleReactionInput();
            }

            if (Input.GetKeyDown(KeyCode.W))
            {
                OnAbilityPressed(0);
            }
            if (Input.GetKeyUp(KeyCode.W))
            {
                CancelHoveredAction();
            }
            if (LeftClicked())
            {
                Ray ray = playerCamera.main.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
                {
                    GameObject hitObject = hit.collider.gameObject;
                    ICharacter c = hitObject.GetComponentInParent<ICharacter>();
                    if (c != null && c.DuelID != null)
                    {
                        playerCanvas.ToggleNameCardTo((int) c.DuelID);
                    }
                    // ind.Show();
                    // ind.Indicate(BattleField.BoardToWorldSpace(c.BoardPosition), 0.6f);
                }
            }
        }

        if (Input.GetKeyUp(KeyCode.U))
        {
            SetPlayerUIActive(!playerUIopen);
        }

        if (Input.GetKeyUp(KeyCode.L))
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
    void HandleTurnInput()
    {
        if (Input.GetKeyUp(KeyCode.Backspace))
        {
            AssignedCharacter.RefundAction(AssignedCharacter.DeclaredTurn.Count - 1);
        }
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = playerCamera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
            {
                GameObject hitObject = hit.collider.gameObject;
                ITargetable t = hitObject.GetComponentInParent<ITargetable>();
                if (t != null)
                {
                    currTarget = t;
                }
            }
        }
    }

    public void DefaultInitializeInput(IAction action)
    {
        SquareIndicator RangeIndicator = (SquareIndicator) im.GetIndicatorOfType("Range", IndicatorType.Square);

        RangeIndicator.IndicateSquare(BattleField.BoardToWorldSpace(ghost.BoardPosition), new Vector3(currAction.TargetRange * 2 + 1, 0, currAction.TargetRange * 2 + 1));
        RangeIndicator.SetColor(IndicatorColor.Orange);
        RangeIndicator.gameObject.GetComponentInChildren<Renderer>().material.SetFloat("_FadeStart", 0.3f);
        RangeIndicator.Show();
    }
    void HandleReactionInput()
    {
        if (Input.GetKeyUp(KeyCode.Return))
        {
            DuelManager.Instance.LockInReaction(AssignedCharacter);
            AssignedCharacter.EndReactionDeclaration();
        }
    }

    public void PlayerLocksInReaction()
    {
        DuelManager.Instance.LockInReaction(AssignedCharacter);
        AssignedCharacter.EndReactionDeclaration();
        im.HideAll();
        im.ResetAll();
    }

    public void HandleMovementInput(IHandlesInput input)
    {
        Ray ray = playerCamera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        Space s;

        SquareIndicator spaceIndicator = (SquareIndicator) im.GetIndicatorOfType("Square", IndicatorType.Square);
        LineIndicator pathIndicator = (LineIndicator) im.GetIndicatorOfType("Line", IndicatorType.Line);

        if (Input.GetKeyUp(KeyCode.Backspace))
        {
            Vector2Int a = ((MoveAction)input).Clear();
            ghost.MoveTo(a);
        }

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Ground))
        {
            s = hit.collider.GetComponent<Space>();
            GameObject hitObject = hit.collider.gameObject;
            spaceIndicator.IndicateSquare(hitObject.transform.position, 1f);
            if (Input.GetMouseButtonUp(1))
            {
                Vector2Int a = ((MovementAim)input).PathTo(s.boardPosition);
                ghost.MoveTo(a);
                PlayerLocksInHovered();
            }
            if (LeftClicked())
            {
                Vector2Int a = ((MovementAim)input).PathTo(s.boardPosition);
                
                pathIndicator.SetLineRenderer((Movement)input);
                pathIndicator.Show();
            }
        }
    }

    public void HandleCardinalDirectionAim(IHandlesInput input)
    {
        Ray ray = playerCamera.main.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);
        float distance;
        
        SquareIndicator AOEIndicator = (SquareIndicator) im.GetIndicatorOfType("Square", IndicatorType.Square);

        if (plane.Raycast(ray, out distance))
        {
            Vector3 playerPos = BattleField.BoardToWorldSpace(AssignedCharacter.ghost.BoardPosition);
            Vector3 worldDirection = ray.GetPoint(distance) - playerPos;
            
            Vector2Int direction = ToCardinalDirection(new Vector2(worldDirection.x, worldDirection.z));

            if (LeftClicked())
            {
                AOEIndicator.UnlockSquare();
            }
            if (input is RectangleAOE rect)
            {
                Vector2Int size = rect.Size;
                Vector3 position = playerPos + Vector3.right * (size.x / 2f * BattleField.Instance.meter - BattleField.Instance.meter * 0.5f);
                AOEIndicator.SquareResetRotation();
                AOEIndicator.IndicateSquare(position, new Vector3(size.x, 0, size.y));
                Quaternion targetRotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up)
                              * Quaternion.Euler(0f, -90f, 0f);
                AOEIndicator.Show();
                AOEIndicator.MoveSquare(position);
                switch ((direction.x, direction.y))
                {
                    case (1, 0): AOEIndicator.SquareRotateAround(playerPos, -90); break;
                    case (0, 1): AOEIndicator.SquareRotateAround(playerPos, 0);break;
                    case (-1, 0): AOEIndicator.SquareRotateAround(playerPos, 90); break;
                    case (0, -1): AOEIndicator.SquareRotateAround(playerPos, 180); break;
                    default: break;
                }

            }
            if (LeftClicked())
            {
                AOEIndicator.LockSquare();
                ((CardinalAiming)input).TargetDirection(direction);
            }
        }
        
    }

    public void HandleFrontBackAim(IHandlesInput input)
    {
        //TODO: Hover Indicator Display
        Ray ray = playerCamera.main.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);
        float distance;

        SquareIndicator AOEIndicator = (SquareIndicator) im.GetIndicatorOfType("Square", IndicatorType.Square);


        if (plane.Raycast(ray, out distance))
        {
            Vector3 playerPos = BattleField.BoardToWorldSpace(AssignedCharacter.ghost.BoardPosition);
            Vector3 worldDirection = ray.GetPoint(distance) - playerPos;

            int sign = Mathf.Sign(worldDirection.x) > 0 ? 1 : -1;
            
            Vector2Int direction = new Vector2Int(sign, 0);

            if (input is RectangleAOE rect)
            {
                Vector2Int size = rect.Size;
                Vector3 position = playerPos + Vector3.right * (size.x / 2f * BattleField.Instance.meter - BattleField.Instance.meter * 0.5f);
                AOEIndicator.SquareResetRotation();
                AOEIndicator.IndicateSquare(position, new Vector3(size.x, 0, size.y));
                // Quaternion targetRotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up)
                //               * Quaternion.Euler(0f, -90f, 0f);
                AOEIndicator.Show();
                AOEIndicator.MoveSquare(position);
                switch ((direction.x, direction.y))
                {
                    case (1, 0): AOEIndicator.SquareRotateAround(playerPos, 0); break;
                    case (0, 1): AOEIndicator.SquareRotateAround(playerPos, 90);break;
                    case (-1, 0): AOEIndicator.SquareRotateAround(playerPos, 180); break;
                    case (0, -1): AOEIndicator.SquareRotateAround(playerPos, 270); break;
                    default: break;
                }
            }
            if (LeftClicked())
            {
                AOEIndicator.LockSquare();
                ((FrontBackAim) input).TargetFrontBack(sign);            
            }
        }
        
    }

    public void HanldeOriginate(IHandlesInput input)
    {
        ((Originate)input).SetOrigin(ghost.BoardPosition);
    }

    public void HandleSingleTarget(IHandlesInput input)
    {
        Ray ray = playerCamera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        SquareIndicator TargetIndicator = (SquareIndicator) im.GetIndicatorOfType("SingleTarget", IndicatorType.Square);
        
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            
            if (t != null && LeftClicked())
            {
                TargetIndicator.UnlockSquare();
            }
            TargetIndicator.Show();
            TargetIndicator.IndicateSquare(BattleField.BoardToWorldSpace(t.BoardPosition), 0.6f);

            if (t != null && LeftClicked())
            {   
                currTarget = t;
                ((SingleTarget)input).TargetCharacter(t);
                TargetIndicator.LockSquare();
            }
        }
    }

    public void HandleSingleTargetAlly(IHandlesInput input)
    {
        Ray ray = playerCamera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        SquareIndicator TargetIndicator = (SquareIndicator) im.GetIndicatorOfType("Square", IndicatorType.Square);

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
        {
            GameObject hitObject = hit.collider.gameObject;
            ICharacter c = hitObject.GetComponentInParent<ICharacter>();
            if (c != null && c.TeamID == AssignedCharacter.TeamID)
            {
                if (LeftClicked())
                {
                    currTarget = c;
                    ((SingleTarget)input).TargetCharacter(c);
                }
                TargetIndicator.Show();
                TargetIndicator.IndicateSquare(BattleField.BoardToWorldSpace(c.BoardPosition), 0.6f);
            }
        }
    }

    public void HandleSpaceSelection(IHandlesInput input)
    {
        Ray ray = playerCamera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        SquareIndicator SpaceIndicator = (SquareIndicator) im.GetIndicatorOfType("Square", IndicatorType.Square);

        SpaceIndicator.Show();
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Ground))
        {
            GameObject hitObject = hit.collider.gameObject;
            SpaceIndicator.IndicateSquare(hitObject.transform.position, 1f);
            if (LeftClicked())
            {
                ((SpaceTarget)input).TargetSpace(hitObject.GetComponent<Space>().boardPosition);
                SpaceIndicator.LockSquare();
            }
        }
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
        playerCanvas.GetComponent<Canvas>().enabled = b;
        playerCamera.gameObject.SetActive(b);
    }

    public void OnAbilityPressed(int id)
    {
        AssignedCharacter.HoverAction(id);
        if (currAction != null)
        {
            playerCanvas.rightHand.Hide();
            abilityConfirmCanvas.SetActive(true);
            if (currAction is ICustomUI)
            {
                ((ICustomUI)currAction).OnOpenUI(playerCamera.main);
            }
            if (currAction is Movement m)
            {
                playerCamera.SetRange(m.spacesLeft);
                playerCamera.GoToView(CameraView.TopLeft);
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

    public void SetCurrReactingTo(IHitBit hb)
    {
        currReactingTo = hb;
    }
    public void OnReactionPressed(int id)
    {
        currReaction = AssignedCharacter.DeclareReaction(currReactingTo, id);
        if (currReaction is IHandlesInput)
        {
            playerCanvas.rightHand.Hide();
            abilityConfirmCanvas.SetActive(true);
            if (currReaction is Movement m)
            {
                ghost.SetMovement((Movement)currReaction);
                playerCamera.SetRange(m.spacesLeft);
                playerCamera.GoToView(CameraView.TopLeft);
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
            playerCanvas.rightHand.ToggleTo(-1);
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
        playerCanvas.rightHand.Reopen();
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
                ghost.EndAction();
            }
        }
        else if (AssignedCharacter.CurrState == PCState.Reacting)
        {
            if ((currReaction is IHandlesInput && ((IHandlesInput)currReaction).isInputComplete) ||
            !(currAction is IHandlesInput))
            {
                playerCanvas.rightHand.Reopen();
                abilityConfirmCanvas.SetActive(false);
                if (currAction is ICustomUI)
                {
                    ((ICustomUI)currAction).OnCloseUI(playerCamera.main);
                }
                currReaction = null;
                ghost.EndAction();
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
   
