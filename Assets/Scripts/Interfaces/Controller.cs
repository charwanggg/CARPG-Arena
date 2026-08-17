using System.Collections.Generic;
using UnityEngine;

public interface Controller
{
    void InitializeController();
    void AddAction(SimpleAction simpleAction);
    void EndTurn();
    void AddReaction(Reaction reaction);
    void SetCurrReactingTo(IHitBit hb);
    void CommitReactions();

    //public void Set
}