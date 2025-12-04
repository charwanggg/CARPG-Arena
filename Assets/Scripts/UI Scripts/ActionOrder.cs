using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ActionOrder : MonoBehaviour
{
    [SerializeField] private RectTransform CardContainer;
    [SerializeField] private ActionOrderCard CardPrefab;
    
    [SerializeField] private float space = 5f;
    [SerializeField] private float animationTime = 0.2f;
    private List<ActionOrderCard> cardsInOrder = new List<ActionOrderCard>();
    public Dictionary<TurnEvent, ActionOrderCard> cardLookup = new Dictionary<TurnEvent, ActionOrderCard>();

    public ActionOrderCard AddCard(TurnEvent t)
    {
        ActionOrderCard card = Instantiate(CardPrefab, CardContainer);
        cardsInOrder.Add(card);
        return card; 
    }

    public void PopCard()
    {
        
    }

    public void MakeNewRound(Round newRound)
    {
        
    }
}
