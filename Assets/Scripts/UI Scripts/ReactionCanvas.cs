using System.Collections.Generic;
using UnityEngine;

public class ReactionCanvas : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Transform container;
    [SerializeField] private GameObject reactionCard;
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    public void InitiailzeReactionCanvas(List<IAction> turn)
    {
        ClearChildren();
        foreach (IAction action in turn)
        {
            if (action.IsAttack)
            {
                GameObject g = Instantiate(reactionCard, container);
                g.GetComponent<ReactionInputCard>().InitializeReactionInput(action);
            }
        }
    }

    void ClearChildren()
    {
        List<GameObject> children = new List<GameObject>();

        foreach (Transform child in container)
        {
            children.Add(child.gameObject);
        }

        foreach (GameObject child in children)
        {
            Destroy(child);
        }
    }
}
