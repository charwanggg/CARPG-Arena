using System.Collections;
using UnityEngine;

public class SkillHoverable : Hoverable
{
    public SkillButton skillCard;
    public override void ReadyHoverInfo()
    {
        if (skillCard.IsActionCard)
        {
            string name = skillCard.SkillAction.Name;
            string actionSTM = $"{skillCard.SkillAction.ActionCost}A {skillCard.SkillAction.STMCost} STM";
            string description = skillCard.SkillAction.Description;
            skillCard.playerCanvas.HoverInfoBox.SetUpInfo(name, actionSTM, description);
            skillCard.playerCanvas.HoverInfoBox.GoToPosition(new Vector2(-1000, -1000));
            skillCard.playerCanvas.HoverInfoBox.Open();
        }
        
    }
    public override void ShowHoverInfo(Vector2 mousePosition)
    {
        
        RectTransform skillRect = skillCard.GetComponent<RectTransform>();
        RectTransform canvasRect = skillCard.playerCanvas.GetComponent<RectTransform>();
        RectTransform infoBoxRect = skillCard.playerCanvas.HoverInfoBox.GetComponent<RectTransform>();

        Vector2 relativePos = canvasRect.InverseTransformPoint(skillRect.position);
        float diffX = skillRect.rect.width / 2f - infoBoxRect.rect.width /2f;
        float diffY = skillRect.rect.height / 2f + infoBoxRect.rect.height /2f;

        skillCard.playerCanvas.HoverInfoBox.GoToPosition(new Vector2(diffX + relativePos.x, infoBoxRect.rect.height /2f + 400f));
        skillCard.playerCanvas.HoverInfoBox.Open();
    }

    private IEnumerator WaitForTextBoxToAdjust()
    {
        yield return null;
        RectTransform skillRect = skillCard.GetComponent<RectTransform>();
        RectTransform canvasRect = skillCard.playerCanvas.GetComponent<RectTransform>();
        RectTransform infoBoxRect = skillCard.playerCanvas.HoverInfoBox.GetComponent<RectTransform>();

        Vector2 relativePos = canvasRect.InverseTransformPoint(skillRect.position);
        float diffX = skillRect.rect.width / 2f - infoBoxRect.rect.width /2f;
        //float diffY = skillRect.rect.height / 2f + infoBoxRect.rect.height /2f;
        Debug.Log("DIFFY" + skillRect.rect.height + " " + infoBoxRect.rect.height);
        skillCard.playerCanvas.HoverInfoBox.GoToPosition(new Vector2(diffX + relativePos.x, infoBoxRect.rect.height /2f + 400f));
        skillCard.playerCanvas.HoverInfoBox.Open();
    }

    public override void HideHoverInfo()
    {
        skillCard.playerCanvas.HoverInfoBox.Close();
    }
}
