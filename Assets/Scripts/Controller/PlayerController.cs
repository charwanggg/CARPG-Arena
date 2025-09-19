using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Hero AssignedCharacter;
    private ICharacter currTarget;
    [SerializeField] private PlayerCanvas playerCanvas;
    [SerializeField] private bool isEnabled;
    private int token;
    private IAction currAction;
    [SerializeField] private PlayerAlerts alertManager;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera UIcamera;
    [SerializeField] private GameObject abilityConfirmCanvas;
    [SerializeField] private GameObject rightHandUI;
    [SerializeField] private Indicator ind;
    private Ghost ghost;

    void Start()
    {
        
    }

    public void InitializeController()
    {
        playerCanvas.InitializeCanvas();
        ind.Hide();

        ghost = AssignedCharacter.ghost;
        Debug.Log(AssignedCharacter + " " + ghost);
    }
    // Update is called once per frame
    void Update()
    {
        if (isEnabled)
        {
            if (AssignedCharacter.CurrState == PCState.Acting)
            {
                if (currAction != null)
                {
                    currAction.HandleInput(this);
                }
                else
                {
                    HandleTurnInput();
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
    }
    void HandleReactionInput()
    {
        if (Input.GetKeyUp(KeyCode.B))
        {
            Debug.Log("Added Block to Reaction");
            AssignedCharacter.DeclareReaction(0);
        }
        if (Input.GetKeyUp(KeyCode.D))
        {
            Debug.Log("Dodging all attacks");
            AssignedCharacter.DeclareReaction(1);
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
    private bool pickedUp;
    private float startHoldTime;
    public void HandleMovementInput(IAction act)
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        Space s;
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Ground))
        {
            s = hit.collider.GetComponent<Space>();
            GameObject hitObject = hit.collider.gameObject;
            ind.MoveIndicator(hitObject.transform.position);
            if (LeftClicked())
            {
                ((MoveAction)currAction).PathTo(s.boardPosition);
                ghost.MoveTo(((MoveAction)currAction).Destination);
            }
        }
    }

    public void HandleCardinalDirectionAim(IAction act)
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
                ((CardinalAiming)act).TargetDirection(direction);
            }
        }
    }

    public void HanldeOriginate(IAction act)
    {
        ((Originate)act).SetOrigin(BattleField.WorldToBoardSpace(ghost.transform.position));
    }

    public void HandleSingleTarget(IAction act)
    {
        if (LeftClicked())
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
                    ((SingleTarget)act).TargetCharacter(c);
                }
            }
        }
    }

    public void HandleSpaceSelection(IAction act)
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        ind.Show();
        if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Ground))
        {
            GameObject hitObject = hit.collider.gameObject;
            ind.MoveIndicator(hitObject.transform.position);
            if (LeftClicked())
            {
                ((SpaceTarget)act).TargetSpace(hitObject.GetComponent<Space>().boardPosition);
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

    public void OnAbilityPressed(int id)
    {
        currAction = AssignedCharacter.HoverAction(id);
        if (currAction != null)
        {
            rightHandUI.SetActive(false);
            abilityConfirmCanvas.SetActive(true);
            // SetAiming(currAction);
        }
        // StartCoroutine(SwitchModesAfterFrame(currAction));
    }

    public void OnMovePressed()
    {
        currAction = AssignedCharacter.HoverAction(0); //0 is MoveAction
        Debug.Log(AssignedCharacter.ghost);
        ghost.SetMoveAction((MoveAction)currAction);
        playerCamera.transform.SetParent(ghost.transform);

        rightHandUI.SetActive(false);
        abilityConfirmCanvas.SetActive(true);
    }

    public void OnLockIn()
    {
        if (AssignedCharacter.DeclaredTurn.Count > 0)
        {
            playerCamera.transform.SetParent(this.transform, worldPositionStays: false);
            AssignedCharacter.SendTurnToDM();
            ind.Hide();
        }
        else
        {
            Debug.Log("Please consume at least 1 Action Count");
        }
    }

    public void PlayerLocksInHovered()
    {
        AssignedCharacter.LockInHoveredAction();
        rightHandUI.SetActive(true);
        abilityConfirmCanvas.SetActive(false);
    }

    private bool LeftClicked()
    {
        if (Input.GetMouseButtonUp(0))
        {
            Debug.Log(!EventSystem.current.IsPointerOverGameObject());
            return !EventSystem.current.IsPointerOverGameObject();
        }
        return false;
    }

    
}
