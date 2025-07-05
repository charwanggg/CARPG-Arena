using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public Hero assignedCharacter;
    private List<IAction> declaredTurn;
    private ICharacter currTarget;
    private int token;
    void Start()
    {
        declaredTurn = new List<IAction>();
    }
    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyUp(KeyCode.A)) {
            IAction a = assignedCharacter.DeclareAction(0, currTarget);
            declaredTurn.Add(a);
            Debug.Log("Added Attack to Turn");
        }
        if (Input.GetKeyUp(KeyCode.Return))
        {
            string turnInput = assignedCharacter.GetCurrInput();
            print(turnInput);
            char[] letters = turnInput.ToCharArray();
            List<IAction> sentTurn = new List<IAction>();
            foreach (IAction a in declaredTurn)
            {
                sentTurn.Add(a);
            }
            DuelManager.Instance.GiveTurn(sentTurn, (int) assignedCharacter.DuelID);
            Debug.Log("Sent Turn to DM");
            declaredTurn = new List<IAction>();
        }
        if (Input.GetMouseButtonDown(0)) {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, DuelManager.Instance.Units)) {
                GameObject hitObject = hit.collider.gameObject;
                ICharacter c;
                if (hitObject.TryGetComponent(out c)) {
                    currTarget = c;
                    Debug.Log("Targetting " + currTarget.name);
                }
            }
        }
    }
}
