using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Hero AssignedCharacter;
    private List<IAction> declaredTurn;
    private ICharacter currTarget;
    [SerializeField] private PlayerCanvas pc;
    [SerializeField] private Camera camera;
    [SerializeField] private bool isEnabled;
    private int token;
    private InputState currInputState;

    public enum InputState
    {
        Default,
        Movement
    }
    void Start()
    {
        declaredTurn = new List<IAction>();
    }

    public void InitializeController()
    {
        pc.InitializeCanvas();
    }
    // Update is called once per frame
    void Update()
    {
        if (isEnabled)
        {
            if (currInputState == InputState.Default)
            {
                if (AssignedCharacter.CurrState == PCState.Acting)
                {
                    HandleTurnInput();
                }
                else if (AssignedCharacter.CurrState == PCState.Reacting)
                {
                    HandleReactionInput();
                }
            }
            else if (currInputState == InputState.Movement)
            {
                HandleMovementInput();
            }
        }
    }

    void HandleTurnInput()
    {
        if (Input.GetKeyUp(KeyCode.A))
        {
            if (currTarget != null)
            {
                IAction a = AssignedCharacter.DeclareAction(0, currTarget);
                declaredTurn.Add(a);
                Debug.Log("Added Attack to Turn");
            }
            else
            {
                Debug.Log("Select a Target");
            }
        }
        if (Input.GetKeyUp(KeyCode.S))
        {
            //TODO
        }
        if (Input.GetKeyUp(KeyCode.Backspace))
        {
            if (declaredTurn.Count > 0)
            {
                int i = declaredTurn.Count - 1;
                IAction a = declaredTurn.ElementAt(i);
                declaredTurn.RemoveAt(i);
                AssignedCharacter.RefundAction();
                Debug.Log("Refunded " + a.name);
            }
        }
        if (Input.GetMouseButtonDown(0))
        {

            Ray ray = camera.ScreenPointToRay(Input.mousePosition);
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


        if (Input.GetKeyUp(KeyCode.Return))
        {
            List<IAction> sentTurn = new List<IAction>();
            foreach (IAction a in declaredTurn)
            {
                sentTurn.Add(a);
            }
            DuelManager.Instance.LockInTurn(sentTurn, (int)AssignedCharacter.DuelID);

            declaredTurn = new List<IAction>();

            //Check that DuelManager received turn
            AssignedCharacter.EndDeclaration(sentTurn);
        }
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

    void HandleMovementInput()
    {
        //TODO
    }

    public void SetEnabled(bool b)
    {
        isEnabled = b;
        pc.GetComponent<Canvas>().enabled = b;
        camera.gameObject.SetActive(b);
    }
}
