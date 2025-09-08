using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Hero AssignedCharacter;
    private ICharacter currTarget;
    [SerializeField] private PlayerCanvas playerCanvas;
    [SerializeField] private bool isEnabled;
    private int token;
    private InputState currInputState;
    private IAction currAction;
    [SerializeField] private GameObject ghostPrefab;
    [SerializeField] private PlayerAlerts alertManager;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera UIcamera;
    [SerializeField] private GameObject AbilityConfirmCanvas;
    [SerializeField] private GameObject RightHandUI;
    private GameObject ghost;
    public enum InputState
    {
        Default,
        Movement,
        CardinalAiming,
        SingleTarget,
    }
    void Start()
    {

    }

    public void InitializeController()
    {
        playerCanvas.InitializeCanvas();
    }
    // Update is called once per frame
    void Update()
    {
        if (isEnabled)
        {
            if (AssignedCharacter.CurrState == PCState.Acting)
            {
                if (ghost == null)
                {
                    ghost = Instantiate(ghostPrefab, AssignedCharacter.transform.GetChild(0).position, AssignedCharacter.transform.rotation);
                }
                switch (currInputState)
                {
                    case InputState.Movement: HandleMovementInput(); break;
                    case InputState.CardinalAiming: HandleCardinalDirectionAim(); break;
                    case InputState.SingleTarget: HandleSingleTarget(); break;
                    default: HandleTurnInput(); break;
                }
            }
            else if (AssignedCharacter.CurrState == PCState.Reacting)
            {
                HandleReactionInput();
            }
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
            print(ray);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
            {
                GameObject hitObject = hit.collider.gameObject;
                ICharacter c = hitObject.GetComponentInParent<ICharacter>();
                if (c != null)
                {
                    currTarget = c;
                    Debug.Log("Targetting " + currTarget.name);
                }
            }
        }
        // if (Input.GetKeyUp(KeyCode.Return))
        // {
        //     camera.transform.SetParent(AssignedCharacter.transform, worldPositionStays: false);
        //     AssignedCharacter.SendTurnToDM();
        //     Destroy(ghost.gameObject);
        //     ghost = null;
        // }
    }
    void HandleReactionInput()
    {
        if (Input.GetKeyUp(KeyCode.B))
        {
            Debug.Log("Added Block to Reaction");
            AssignedCharacter.DeclareReaction(0);
        }
        if (Input.GetKeyUp(KeyCode.Space))
        {
            Debug.Log("Skipped Blocking this attack");
            AssignedCharacter.ChangeCurrReacting(1);
        }
        if (Input.GetKeyUp(KeyCode.Return))
        {
            DuelManager.Instance.LockInReaction(AssignedCharacter);
            AssignedCharacter.EndReactionDeclaration();
        }
    }

    //MOVEMENT
    void HandleMovementInput()
    {
        //Do facing direciton;
        Vector2Int? dir = null;
        if (Input.GetKeyUp(KeyCode.W))
        {
            dir = new Vector2Int(0, 1);
        }
        if (Input.GetKeyUp(KeyCode.A))
        {
            dir = new Vector2Int(1, 0);
        }
        if (Input.GetKeyUp(KeyCode.S))
        {
            dir = new Vector2Int(0, -1);
        }
        if (Input.GetKeyUp(KeyCode.D))
        {
            dir = new Vector2Int(-1, 0);
        }
        if (dir != null)
        {
            Vector2Int newBoardPos = BattleField.WorldToBoardSpace(ghost.transform.position) + (Vector2Int)dir;
            //Debug.Log(newBoardPos + " " + BattleField.Instance.isLegalSpace(newBoardPos) + " " + BattleField.Instance.Board[newBoardPos.x, newBoardPos.y].onThisSpace);
            if (BattleField.Instance.isLegalSpace(newBoardPos))
            {
                if (((MoveAction)currAction).Add(new MoveBit(AssignedCharacter, newBoardPos, AssignedCharacter.SPD)))
                {
                    ghost.transform.position = BattleField.BoardToWorldDelta(newBoardPos);
                }
            }
            dir = null;
        }
    }

    void HandleCardinalDirectionAim()
    {
        //TODO: Hover Indicator Display
        if (Input.GetMouseButtonUp(0))
        {
            Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
            Plane plane = new Plane(Vector3.up, AssignedCharacter.ObjectTransform.position);
            float distance;

            if (plane.Raycast(ray, out distance))
            {
                Vector3 worldDirection = ray.GetPoint(distance) - AssignedCharacter.ObjectTransform.position;
                Vector2Int direction = ToCardinalDirection(new Vector2(worldDirection.x, worldDirection.z));
                Debug.Log(worldDirection + " " + direction);

                ((CardinalAiming)currAction).TargetDirection(direction);
                ((Originate)currAction).SetOrigin(BattleField.WorldToBoardSpace(ghost.transform.position));
            }
        }
    }

    void HandleSingleTarget()
    {
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units))
            {
                GameObject hitObject = hit.collider.gameObject;
                ICharacter c = hitObject.GetComponentInParent<ICharacter>();
                if (c != null)
                {
                    currTarget = c;
                    ((SingleTarget)currAction).TargetCharacter(currTarget);
                    Debug.Log("Targetting " + currTarget.name);
                }
            }
        }
    }

    public enum CardinalDirection { North, South, East, West }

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
        UIcamera.gameObject.SetActive(b);
    }

    private void SetAiming(IAction action)
    {
        if (action is SingleTarget)
        {
            if (currTarget != null)
            {
                ((SingleTarget)currAction).TargetCharacter(currTarget);
                PlayerLocksInHovered();
            }
            else
            {
                currInputState = InputState.SingleTarget;
            }
        }
        if (action is CardinalAiming)
        {
            currInputState = InputState.CardinalAiming;
        }
        if (action is MoveAction)
        {
            currInputState = InputState.Movement;
        }
        if (action == null)
        {
            currInputState = InputState.Default;
        }
    }

    public void OnAbilityPressed(int id)
    {
        currAction = AssignedCharacter.HoverAction(id);
        StartCoroutine(SwitchModesAfterFrame(currAction));
    }

    public void OnMovePressed()
    {
        currAction = AssignedCharacter.HoverAction(0); //0 is MoveAction
        ghost.GetComponent<Ghost>().SetMoveAction((MoveAction)currAction);
        playerCamera.transform.SetParent(ghost.transform);
        StartCoroutine(SwitchModesAfterFrame(currAction));
    }

    public void OnLockIn()
    {
        if (AssignedCharacter.DeclaredTurn.Count > 0)
        {
            playerCamera.transform.SetParent(this.transform, worldPositionStays: false);
            AssignedCharacter.SendTurnToDM();
            Destroy(ghost.gameObject);
            ghost = null;
        }
    }

    public IEnumerator SwitchModesAfterFrame(IAction currAction)
    {
        yield return null;
        RightHandUI.SetActive(false);
        AbilityConfirmCanvas.SetActive(true);
        SetAiming(currAction);
        
    }

    public void PlayerLocksInHovered()
    {
        AssignedCharacter.LockInHoveredAction();
        currInputState = InputState.Default;
        RightHandUI.SetActive(true);
        AbilityConfirmCanvas.SetActive(false);
    }

    
}
