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
    private PlayerController pc;

    public void Initialize(PlayerController playerController)
    {
        pc = playerController;
    }

    public void PopCard()
    {
        
    }

    public void MakeNewRound(Round newRound)
    {
        currentRound = newRound;
        UpdateTurnOrder();
    }

    public void OnEnable()
    {
        UpdateTurnOrder();
    }
    public void UpdateTurnOrder()
    {
        if (currentRound == null) return;

        float y = 0;
        List<TurnEvent> roundEvent = currentRound.asList();
        List<TurnEvent> toRemove = new List<TurnEvent>();

        //REMOVE ANY CARDS NOT IN THE ROUND ANYMORE
        foreach (TurnEvent t in cardLookup.Keys)
        {
            ActionOrderCard card = cardLookup[t];
            if (!roundEvent.Contains(t) && currentRound.CurrentTurn != t)
            {
                card.BeginRemove(animationTime);
                toRemove.Add(t);
            }
        }
        foreach (TurnEvent t in toRemove)
        {
            cardLookup.Remove(t);
        }

        //UPDATE OR CREATE THE CURRENT TURN CARD
        TurnEvent currentTurn = currentRound.CurrentTurn;
        Vector3 newScale = new Vector3(0.8f, 0.8f, 1f);
        ActionOrderCard firstCard; 
        if (currentTurn != null && cardLookup.TryGetValue(currentTurn, out firstCard))
        {
            firstCard.BeginAnimate(new Vector2(0, y), newScale, animationTime);
            y -= firstCard.Height * newScale.y + space;
            firstCard.UpdateActionCount();
        }
        else if (currentTurn != null)
        {
            firstCard = Instantiate(CardPrefab, CardContainer);
            cardLookup[currentTurn] = firstCard;
            firstCard.Initialize(pc, currentTurn);
            firstCard.BeginAnimate(new Vector2(0, y), newScale, animationTime);
            y -= firstCard.Height * newScale.y + space;
            firstCard.UpdateActionCount();
        }

        //UPDATE OR CREATE THE REST OF THE CARDS
        foreach (TurnEvent t in roundEvent)
        {   
            ActionOrderCard card;
            newScale = new Vector3(0.8f, 0.8f, 1f);
            if (cardLookup.TryGetValue(t, out card))
            {                
                card.BeginAnimate(new Vector2(0, y), newScale, animationTime);
                y -= card.Height * newScale.y + space;
            } 
            else
            {
                card = Instantiate(CardPrefab, CardContainer);
                cardLookup[t] = card;
                card.Initialize(pc, t);
                card.BeginAnimate(new Vector2(0, y), newScale, animationTime);
                y -= card.Height * newScale.y + space;
            }
            card.UpdateActionCount();
        }
    }
}
