using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ReactionInputCard : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Transform attackContainer;
    [SerializeField] private Transform reactContainer;

    [Header("Prefabs")]
    [SerializeField] private GameObject emptyReactSquare;
    private IAction action;

    private List<GameObject> reactSquares;
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void InitializeReactionInput(IAction a)
    {
        action = a;
        int i = 0;
        reactSquares = new List<GameObject>();
        foreach (IActionBit bit in action.Bits)
        {
            if (bit is IHitBit)
            {
                GameObject g = Instantiate(emptyReactSquare, reactContainer);
                reactSquares.Add(g);
                int ind = i;
                ((IHitBit)bit).OnReactToHit += (a) => UpdateReactionInputBox(ind, a);
                i++;
            }
        }
        Instantiate(action.Token, attackContainer);
    }

    public void UpdateReactionInputBox(int ind, IReaction r)
    {
        //Debug.Log("IND" + ind + " " + reactSquares.Count);
        if (r == null)
        {
            Destroy(reactSquares.ElementAt(ind).transform.GetChild(0).gameObject);
        }
        else
        {
            Instantiate(r.Token, reactSquares.ElementAt(ind).transform);
        }
    }
}
