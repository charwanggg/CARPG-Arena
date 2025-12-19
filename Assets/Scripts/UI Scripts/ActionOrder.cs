using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class ActionOrder : MonoBehaviour
{
    [SerializeField] private RectTransform CardContainer;
    [SerializeField] private ActionOrderCard CardPrefab;
    
    [SerializeField] private float space = 5f;
    [SerializeField] private float animationTime = 2f;
    public Dictionary<TurnEvent, ActionOrderCard> cardLookup = new Dictionary<TurnEvent, ActionOrderCard>();
    private Round currentRound;
    public void PopCard()
    {
        
    }

    public void MakeNewRound(Round newRound)
    {
        currentRound = newRound;
        Debug.Log("MADE NEW ROUND " + currentRound);
        UpdateTurnOrder();
    }

    public void UpdateTurnOrder()
    {
        int i = 0;
        float y = 0;
        List<TurnEvent> roundEvent = currentRound.asList();
        List<TurnEvent> toRemove = new List<TurnEvent>();
        foreach (TurnEvent t in cardLookup.Keys)
        {
            ActionOrderCard card = cardLookup[t];
            if (!roundEvent.Contains(t))
            {
                card.BeginRemove(animationTime);
                toRemove.Add(t);
            }
        }
        foreach (TurnEvent t in toRemove)
        {
            cardLookup.Remove(t);
        }
        foreach (TurnEvent t in currentRound.asList())
        {   
            ActionOrderCard card;
            Vector3 newScale = (i == 0) ? new Vector3(1.2f, 1.2f, 1f) : new Vector3(1f, 1f, 1f);
            if (cardLookup.TryGetValue(t, out card))
            {                
                card.BeginAnimate(new Vector2(0, y), newScale, animationTime);
                y -= card.Height * newScale.y + space;
            } 
            else
            {
                card = Instantiate(CardPrefab, CardContainer);
                cardLookup[t] = card;
                card.Initialize(t);
                card.BeginAnimate(new Vector2(0, y), newScale, animationTime);
                y -= card.Height * newScale.y + space;
            }
            card.UpdateActionCount();
            i++;
        }
    }
}
