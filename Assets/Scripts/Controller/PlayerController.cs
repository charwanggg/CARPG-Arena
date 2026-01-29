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
    private IAction currAction;
    private IReaction currReaction;
    [SerializeField] private PlayerAlerts alertManager;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera UIcamera;
    [SerializeField] private GameObject abilityConfirmCanvas;
    [SerializeField] private Indicator ind;
    public Ghost ghost { get; private set; }

    public void InitializeController()
    {
        playerCanvas.InitializeCanvas();
        ind.HideAll();
        ghost = AssignedCharacter.ghost;

        DuelManager.Instance.OnResolvable += (r) =>
        {
            if (r is SingleTarget)
            {
                SingleTarget st = (SingleTarget)r;
                List<Vector3> locations = new List<Vector3>();
                locations.Add(BattleField.BoardToWorldSpace(st.Target.BoardPosition));
                IAction a = (IAction)r;
                locations.Add(BattleField.BoardToWorldSpace(a.Actor.BoardPosition));
                CameraManager.Instance.FocusCamera(playerCamera, locations);
            }
            else if (r is Movement)
            {
                Movement m = (Movement)r;
                List<Vector3> locations = new List<Vector3>();
                locations.Add(BattleField.BoardToWorldSpace(m.Destination));
                IAction a = (IAction)r;
                locations.Add(BattleField.BoardToWorldSpace(a.Actor.BoardPosition));
                CameraManager.Instance.FocusCamera(playerCamera, locations);
            }
            else if (r is IAction)
            {
                IAction a = (IAction)r;
                List<Vector3> locations = new List<Vector3>
                {
                    BattleField.BoardToWorldSpace(a.Actor.BoardPosition)
                };
                CameraManager.Instance.FocusCamera(playerCamera, locations);
            }
            
        };
        DuelManager.Instance.OnResolutionEnded += (c) =>
        {
            CameraManager.Instance.SetCamera(playerCamera.transform, CameraView.Default);
        };
        CameraManager.Instance.SetCamera(playerCamera.transform, CameraView.Default);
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

            if (LeftClicked())
            {
                Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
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

        if (Input.GetKeyUp(KeyCode.R))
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
            Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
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
    }

    public void HandleMovementInput(IHandlesInput input)
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        Space s;
        ind.Show(IndicatorType.Square);

        if (Input.GetKeyUp(KeyCode.Backspace))
        {
            Vector2Int a = ((MoveAction)input).Clear();
            ghost.MoveTo(a);
        }

        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Ground))
        {
            s = hit.collider.GetComponent<Space>();
            GameObject hitObject = hit.collider.gameObject;
            ind.IndicateSquare(hitObject.transform.position, 1f);
            if (LeftClicked())
            {
                Vector2Int a = ((MovementAim)input).PathTo(s.boardPosition);
                ghost.MoveTo(a);
                ind.Show(IndicatorType.Line);
                ind.SetLineRenderer((Movement)input);
            }
        }
    }

    public void HandleCardinalDirectionAim(IHandlesInput input)
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);
        float distance;
        

        if (plane.Raycast(ray, out distance))
        {
            Vector3 playerPos = BattleField.BoardToWorldSpace(AssignedCharacter.ghost.boardPosition);
            Vector3 worldDirection = ray.GetPoint(distance) - playerPos;
            
            Vector2Int direction = ToCardinalDirection(new Vector2(worldDirection.x, worldDirection.z));
            //Debug.Log(direction);

            if (LeftClicked())
            {
                ind.UnlockSquare();
            }
            if (input is RectangleAOE rect)
            {
                Vector2Int size = rect.Size;
                Vector3 position = playerPos + Vector3.right * (size.x / 2f * BattleField.Instance.meter - BattleField.Instance.meter * 0.5f);
                ind.SquareResetRotation();
                ind.IndicateSquare(position, new Vector3(size.x, 0, size.y));
                Quaternion targetRotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up)
                              * Quaternion.Euler(0f, -90f, 0f);
                ind.Show(IndicatorType.Square);
                ind.MoveSquare(position);
                switch ((direction.x, direction.y))
                {
                    case (1, 0): ind.SquareRotateAround(playerPos, -90); break;
                    case (0, 1): ind.SquareRotateAround(playerPos, 0);break;
                    case (-1, 0): ind.SquareRotateAround(playerPos, 90); break;
                    case (0, -1): ind.SquareRotateAround(playerPos, 180); break;
                    default: break;
                }
                //ind.RotateSquare(targetRotation);

            }
            if (LeftClicked())
            {
                ind.LockSquare();
                ((CardinalAiming)input).TargetDirection(direction);
            }
        }
        
    }

    public void HandleFrontBackAim(IHandlesInput input)
    {
        //TODO: Hover Indicator Display
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);
        float distance;

        if (plane.Raycast(ray, out distance))
        {
            Vector3 playerPos = BattleField.BoardToWorldSpace(AssignedCharacter.ghost.boardPosition);
            Vector3 worldDirection = ray.GetPoint(distance) - playerPos;

            int sign = Mathf.Sign(worldDirection.x) > 0 ? 1 : -1;
            
            Vector2Int direction = new Vector2Int(sign, 0);

            if (input is RectangleAOE rect)
            {
                Vector2Int size = rect.Size;
                Vector3 position = playerPos + Vector3.right * (size.x / 2f * BattleField.Instance.meter - BattleField.Instance.meter * 0.5f);
                ind.SquareResetRotation();
                ind.IndicateSquare(position, new Vector3(size.x, 0, size.y));
                // Quaternion targetRotation = Quaternion.LookRotation(new Vector3(direction.x, 0f, direction.y), Vector3.up)
                //               * Quaternion.Euler(0f, -90f, 0f);
                ind.Show(IndicatorType.Square);
                ind.MoveSquare(position);
                switch ((direction.x, direction.y))
                {
                    case (1, 0): ind.SquareRotateAround(playerPos, 0); break;
                    case (0, 1): ind.SquareRotateAround(playerPos, 90);break;
                    case (-1, 0): ind.SquareRotateAround(playerPos, 180); break;
                    case (0, -1): ind.SquareRotateAround(playerPos, 270); break;
                    default: break;
                }
            }
            if (LeftClicked())
            {
                ind.LockSquare();
                ((FrontBackAim) input).TargetFrontBack(sign);            
            }
        }
        
    }

    public void HanldeOriginate(IHandlesInput input)
    {
        ((Originate)input).SetOrigin(ghost.boardPosition);
    }

    public void HandleSingleTarget(IHandlesInput input)
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
        {
            GameObject hitObject = hit.collider.gameObject;
            ITargetable t = hitObject.GetComponentInParent<ITargetable>();
            if (t != null && LeftClicked())
            {
                currTarget = t;
                ((SingleTarget)input).TargetCharacter(t);
            }
            ind.Show(IndicatorType.Square);
            ind.IndicateSquare(BattleField.BoardToWorldSpace(t.BoardPosition), 0.6f);
        }
    }

    public void HandleSingleTargetAlly(IHandlesInput input)
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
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
                ind.Show(IndicatorType.Square);
                ind.IndicateSquare(BattleField.BoardToWorldSpace(c.BoardPosition), 0.6f);
            }
        }
    }

    public void HandleSpaceSelection(IHandlesInput input)
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        ind.Show(IndicatorType.Square);
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Ground))
        {
            GameObject hitObject = hit.collider.gameObject;
            ind.IndicateSquare(hitObject.transform.position, 1f);
            if (LeftClicked())
            {
                ((SpaceTarget)input).TargetSpace(hitObject.GetComponent<Space>().boardPosition);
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
        //playerCanvas.gameObject.SetActive(b);
        playerCamera.gameObject.SetActive(b);
        UIcamera.gameObject.SetActive(b);
    }

    public void OnAbilityPressed(int id)
    {
        currAction = AssignedCharacter.HoverAction(id);
        if (currAction != null)
        {
            playerCanvas.rightHand.Hide();
            abilityConfirmCanvas.SetActive(true);
            if (currAction is ICustomUI)
            {
                ((ICustomUI)currAction).OnOpenUI(playerCamera);
            }
            if (currAction is Movement)
            {
                ghost.SetMovement((Movement)currAction);
                CameraManager.Instance.SetCamera(playerCamera.transform, CameraView.TopDown);
            }
        }
    }

    public void OnReactionPressed(int id)
    {
        currReaction = AssignedCharacter.DeclareReaction(id);
        if (currReaction is IHandlesInput)
        {
            playerCanvas.rightHand.Hide();
            abilityConfirmCanvas.SetActive(true);
            if (currReaction is Movement)
            {
                ghost.SetMovement((Movement)currAction);
                CameraManager.Instance.SetCamera(playerCamera.transform, CameraView.TopDown);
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

    public void OnSavePressed()
    {
        currAction = AssignedCharacter.HoverAction(5);
        playerCanvas.rightHand.Hide();
        abilityConfirmCanvas.SetActive(true);
    }


    public void OnJumpPressed()
    {
        currAction = AssignedCharacter.HoverAction(2); //2 is Jump
        playerCanvas.rightHand.Hide();
        abilityConfirmCanvas.SetActive(true);
    }
    public void OnLockIn()
    {
        if (AssignedCharacter.DeclaredTurn.Count > 0)
        {
            playerCamera.transform.SetParent(this.transform, worldPositionStays: false);
            AssignedCharacter.SendTurnToDM();
            ind.HideAll();
            playerCanvas.rightHand.ToggleTo(-1);
        }
        else
        {
            Debug.Log("Please consume at least 1 Action Count");
        }
    }

    public void CancelHoveredAction()
    {
        // AssignedCharacter.UnhoverAction();
        PlayerLocksInHovered();
        AssignedCharacter.RefundAction(AssignedCharacter.DeclaredTurn.Count - 1);
        CameraManager.Instance.SetCamera(playerCamera.transform, CameraView.Default);
    }

    public void PlayerLocksInHovered()
    {
        if (AssignedCharacter.CurrState == PCState.Acting)
        {
            if (currAction.isInputComplete)
            {
                AssignedCharacter.LockInHoveredAction();
                playerCanvas.rightHand.Reopen();
                abilityConfirmCanvas.SetActive(false);
                if (currAction is ICustomUI)
                {
                    ((ICustomUI)currAction).OnCloseUI(playerCamera);
                }
                currAction = null;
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
                    ((ICustomUI)currAction).OnCloseUI(playerCamera);
                }
                currReaction = null;
                ghost.EndAction();
            }
        }
        CameraManager.Instance.SetCamera(playerCamera.transform, CameraView.Default);
        ind.HideAll();
        ind.ResetAll();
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
   
