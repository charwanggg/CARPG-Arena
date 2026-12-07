using UnityEngine;

public class SkillHoverable : Hoverable
{
    public SkillButton skillCard;

    private bool HasHoverInfo => skillCard.IsActionCard || !string.IsNullOrEmpty(skillCard.SkillReaction?.Description);

    public override void ReadyHoverInfo()
    {
        if (!HasHoverInfo) return;

        HoverInfoBox hoverInfoBox = skillCard.playerCanvas.HoverInfoBox;
        hoverInfoBox.CancelPendingClose();

        if (skillCard.IsActionCard)
        {
            string name = skillCard.SkillAction.ActionName;
            string actionSTM = $"{skillCard.SkillAction.Cost.ActionCount}A {skillCard.SkillAction.Cost.Stamina} STM";
            string description = skillCard.SkillAction.Description;
            hoverInfoBox.SetUpInfo(name, actionSTM, description);
        }
        else
        {
            Reaction reaction = skillCard.SkillReaction;
            hoverInfoBox.SetUpInfo(reaction.Name, $"{reaction.ActionCost}A {reaction.STMCost} STM", reaction.Description);
        }
    }

    public override void ShowHoverInfo(Vector2 mousePosition)
    {
        if (!HasHoverInfo) return;

        HoverInfoBox hoverInfoBox = skillCard.playerCanvas.HoverInfoBox;
        RectTransform skillRect = skillCard.GetComponent<RectTransform>();
        RectTransform infoBoxRect = hoverInfoBox.GetComponent<RectTransform>();
        RectTransform infoBoxParent = infoBoxRect.parent as RectTransform;

        Vector3 skillWorldLeft = skillRect.TransformPoint(
            new Vector2(skillRect.rect.xMin, skillRect.rect.center.y));
        float skillLeftXInParent = infoBoxParent.InverseTransformPoint(skillWorldLeft).x;
        float anchorXInParent = Mathf.Lerp(
            infoBoxParent.rect.xMin,
            infoBoxParent.rect.xMax,
            infoBoxRect.anchorMin.x);
        float alignedPivotX = skillLeftXInParent - infoBoxRect.rect.xMin;

        hoverInfoBox.GoToPosition(new Vector2(alignedPivotX - anchorXInParent - 50, 0f));
        hoverInfoBox.Open();
    }

    public override void HideHoverInfo()
    {
        skillCard.playerCanvas.HoverInfoBox.CloseAfterDelay();
    }
}
