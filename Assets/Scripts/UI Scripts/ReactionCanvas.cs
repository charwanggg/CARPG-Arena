using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public class ReactionCanvas : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private Transform container;
    [SerializeField] private GameObject reactionCard;
    [SerializeField] private Image AttackerIcon;
    [SerializeField] private Image ReactorIcon;
    [SerializeField] private PlayerController pc;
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
        ReactorIcon.sprite = pc.AssignedCharacter.Icon; 
        AttackerIcon.sprite = turn.ElementAt(0).Actor.Icon;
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
