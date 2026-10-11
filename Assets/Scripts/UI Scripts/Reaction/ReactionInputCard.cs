using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ReactionInputCard : SelectableButton, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private RectContainer attackContainer;
    [SerializeField] private Transform reactContainer;
    [SerializeField] private TextMeshProUGUI actionNameText;
    [SerializeField] private TextMeshProUGUI actinoCountText;
    [SerializeField] private Image targetImage;
    [SerializeField] private Color baseColor;
    [SerializeField] private Color hoverColor;
    [SerializeField] private Color selectedColor;
    [Header("Prefabs")]
    [SerializeField] private ReactionHitToken emptyReactSquare;
    private ReactionCanvas rc;
    private SimpleAction action;
    private PlayerController pc;
    public List<ReactionHitToken> reactHitTokens;
    private bool isSelected;
    private GhostState before;
    private GhostState after;
    private HashSet<ITargetable> affected;
    private bool useDottedLines;
    private readonly List<HitBitSubscription> hitBitSubscriptions = new();

    private sealed class HitBitSubscription
    {
        public IHitBit HitBit;
        public Action<Reaction> ReactionAdded;
        public Action<Reaction> ReactionRemoved;
    }

    public void InitializeReactionInput(SimpleAction a, PlayerController p, ReactionCanvas r, GhostState be, GhostState af, SelectableButtonGroup sbg)
    {
        UnsubscribeFromHitBits();

        base.Init(sbg);
        action = a;
        pc = p;
        rc = r;
        before = be;
        after = af;
        int i = 0;
        reactHitTokens = new List<ReactionHitToken>();
        affected = new HashSet<ITargetable>();

        bool isAoe = false;
        foreach (IActionBit bit in action.Bits)
        {
            if (bit is IHitBit hb)
            {
                ReactionHitToken rht = Instantiate(emptyReactSquare, reactContainer);
                reactHitTokens.Add(rht);
                rht.Initialize(p, hb, rc);

                Action<Reaction> reactionAdded = rht.SetReaction;
                Action<Reaction> reactionRemoved = reaction => rht.RemoveReactionFor(reaction.Reactor as Hero);
                hb.OnReactionAdded += reactionAdded;
                hb.OnReactionRemoved += reactionRemoved;
                hitBitSubscriptions.Add(new HitBitSubscription
                {
                    HitBit = hb,
                    ReactionAdded = reactionAdded,
                    ReactionRemoved = reactionRemoved
                });
            }
            
            if (bit is SingleTargetHit st)
            {
                affected.Add(st.Target);   
            } 
            else if (bit is AOEHit aoe)
            {
                affected.AddRange(aoe.GetAllThreatenedTargets());
                isAoe = true;
            }
        }

        useDottedLines = (!isAoe) && (before.BoardPosition == after.BoardPosition);

        GameObject t = Instantiate(action.Token);
        attackContainer.Insert(t.GetComponent<RectTransform>());

        actionNameText.text = a.ActionName;
        actinoCountText.text = a.Cost.ActionCount + "";
    }

    private void OnDisable()
    {
        UnsubscribeFromHitBits();
    }

    private void OnDestroy()
    {
        UnsubscribeFromHitBits();
    }

    private void UnsubscribeFromHitBits()
    {
        foreach (HitBitSubscription subscription in hitBitSubscriptions)
        {
            subscription.HitBit.OnReactionAdded -= subscription.ReactionAdded;
            subscription.HitBit.OnReactionRemoved -= subscription.ReactionRemoved;
        }

        hitBitSubscriptions.Clear();
    }

    public void DeselectAll()
    {
        foreach (ReactionHitToken rht in reactHitTokens)
        {
            rht.Deselect();
        }
    }

    public void HandleOnSelect()
    {
        if (action == null) return;
        HashSet<Vector3> locations = CameraWrapper.GetCriticalLocations(action, false);
        locations.Add(BattleField.Instance.BoardToWorldSpace(before.BoardPosition));
        
        pc.im.HideAll();

        if (before.BoardPosition != action.ActionUser.BoardPosition)
        {
            GhostIndicator ghostbefore = (GhostIndicator) pc.im.GetIndicatorOfType("BeforeGhost", IndicatorType.Ghost);
        
            ghostbefore.GhostObj.SetActor(before.Actor);
            ghostbefore.GhostObj.SetColor(GhostColors.Red);
            ghostbefore.MoveIndicator(before.BoardPosition);
            ghostbefore.Show();
        
        }
        
        // Debug.Log("Ghost Before" + before);
        
        if (before.BoardPosition != after.BoardPosition)
        {
            locations.Add(BattleField.Instance.BoardToWorldSpace(after.BoardPosition));
            GhostIndicator ghostafter = (GhostIndicator) pc.im.GetIndicatorOfType("AfterGhost", IndicatorType.Ghost);
            
            ghostafter.GhostObj.SetColor(GhostColors.Red);
            ghostafter.GhostObj.SetActor(after.Actor);
            
            ghostafter.MoveIndicator(after.BoardPosition);
            ghostafter.Show();
            

            
            if (action is Movement m)
            {
                ArrowIndicator arrow = (ArrowIndicator) pc.im.GetIndicatorOfType("Arrow", IndicatorType.Arrow);
                arrow.Show();
                arrow.SetMovement(m);
            }
        }

        int i = 1;
        foreach (ITargetable t in affected)
        {
            String name = $"Ring{i}";
            
            RingIndicator ring = (RingIndicator) pc.im.GetIndicatorOfType(name, IndicatorType.Ring);
            ring.Show();
            ring.SetColor(IndicatorColor.Red);
            ring.MoveIndicator(t.BoardPosition);

            if (useDottedLines)
            {
                name = $"Dotted{i}";
                DottedLineIndicator dotline = (DottedLineIndicator) pc.im.GetIndicatorOfType(name, IndicatorType.DottedLine);
                dotline.Show();
                dotline.SetColor(IndicatorColor.Red);
                dotline.BuildStartEnd(before.BoardPosition, t.BoardPosition);
            }
            i++;
        }
        Vector3 reactorLocation = BattleField.Instance.BoardToWorldSpace(
            pc.AssignedCharacter.BoardPosition);
        pc.PlayerCamera.FocusCameraOffsetForReactions(locations, reactorLocation);
    }

    public override void SetSelected(bool selected)
    {
        isSelected = selected;
        if (isSelected)
        {
            OnSelectEvent.Invoke();
            HandleOnSelect();
        }
        UpdateVisual();
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!isSelected)
            targetImage.color = hoverColor;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!isSelected)
            targetImage.color = baseColor;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        group.Select(this);
    }

    private void UpdateVisual()
    {
        targetImage.color = isSelected ? selectedColor : baseColor;
    }

    // public void UpdateReactionInputBox(int ind, Reaction r)
    // {
    //     if (ReferenceEquals(r.Reactor, pc.AssignedCharacter))
    //     {
    //         GameObject g = Instantiate(r.Token, reactHitTokens.ElementAt(ind).transform);
    //         g.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
    //         reactHitTokens.ElementAt(ind).Insert(g);
    //     }
    // }

    // public void ClearReactionInputBox(int ind, Reaction r)
    // {
    //     if (!this.gameObject.activeInHierarchy) return;
    //     if (ReferenceEquals(r.Reactor, pc.AssignedCharacter))
    //     {
    //         reactHitTokens.ElementAt(ind).RemoveReactToken();
    //     }
    // }
}
