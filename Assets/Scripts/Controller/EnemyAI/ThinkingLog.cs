using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

public static class ThinkingLog
{
    private static readonly object FileLock = new object();

    public static string FilePath =>
        Path.Combine(Application.dataPath, "ThinkingLog.txt");

    public static ThinkingLogPass BeginPass(Actor actor, int baselineScore)
    {
        return new ThinkingLogPass(actor, baselineScore);
    }

    internal static void Append(string text)
    {
        try
        {
            lock (FileLock)
            {
                Debug.Log("Appending thinking log");
                File.AppendAllText(FilePath, text, Encoding.UTF8);
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not write AI thinking log: {exception.Message}");
        }
    }

    public static void LogReactionPass(Actor actor, int plansEvaluated,
        string selectedPlan, string status)
    {
        string actorName = actor != null ? actor.name : "Unknown Actor";
        int actorId = actor?.DuelID ?? -1;
        StringBuilder entry = new StringBuilder()
            .AppendLine("==================================================")
            .AppendLine($"{DateTime.Now:O} | {actorName} | Duel ID {actorId} | Reactions")
            .AppendLine($"Reaction plans evaluated: {plansEvaluated}")
            .AppendLine($"Selected: {selectedPlan ?? "No reaction"}")
            .AppendLine($"Thinking status: {status}")
            .AppendLine();
        Append(entry.ToString());
    }
}

public sealed class ThinkingLogPass
{
    private readonly StringBuilder builder = new StringBuilder();
    private int candidateCount;
    private int declaredCount;
    private readonly StringBuilder declaredActions = new StringBuilder();
    private bool finalized;

    internal ThinkingLogPass(Actor actor, int baselineScore)
    {
        string actorName = actor != null ? actor.name : "Unknown Actor";
        int actorId = actor?.DuelID ?? -1;

        builder.AppendLine("==================================================");
        builder.AppendLine($"{DateTime.Now:O} | {actorName} | Duel ID {actorId}");
        builder.AppendLine($"Baseline score: {baselineScore}");
        builder.AppendLine("Candidates:");
    }

    public void LogCandidate(SimpleAction candidate, int score, int branchesSearched)
    {
        candidateCount++;
        builder.Append("  ")
            .Append(candidateCount)
            .Append(". ")
            .Append(Describe(candidate))
            .Append(" | Score: ")
            .Append(score)
            .Append(" | Branches searched: ")
            .AppendLine(branchesSearched.ToString());
    }

    public void Complete(SimpleAction selectedAction, int selectedScore,
        int nodesSearched, int reactionPlansEvaluated, string worstReactionPlan,
        string status)
    {
        if (finalized) return;
        finalized = true;
        if (candidateCount == 0)
        {
            builder.AppendLine("  None");
        }

        builder.Append("Selected: ")
            .Append(Describe(selectedAction))
            .Append(" | Score: ")
            .AppendLine(selectedScore.ToString());
        builder.AppendLine("Declared actions:");
        if (declaredCount == 0) builder.AppendLine("  None");
        else builder.Append(declaredActions);
        builder.Append("Reaction plan combinations evaluated for selected actions: ")
            .AppendLine(reactionPlansEvaluated.ToString());
        builder.Append("Worst observed reaction plan: ")
            .AppendLine(worstReactionPlan ?? "None");
        builder.Append("Total nodes searched: ")
            .AppendLine(nodesSearched.ToString());
        builder.Append("Thinking status: ").AppendLine(status);
        builder.AppendLine();

        ThinkingLog.Append(builder.ToString());
    }

    public void Abort(string reason)
    {
        if (finalized) return;
        finalized = true;
        if (candidateCount == 0) builder.AppendLine("  None");
        builder.Append("Thinking status: Cut off — ")
            .AppendLine(reason)
            .AppendLine();
        ThinkingLog.Append(builder.ToString());
    }

    public void LogDeclaredAction(SimpleAction action)
    {
        declaredCount++;
        declaredActions.Append("  ")
            .Append(declaredCount)
            .Append(". ")
            .AppendLine(Describe(action, true));
    }

    private static string Describe(SimpleAction action, bool declarationDetails = false)
    {
        if (action == null) return "None";

        StringBuilder description = new StringBuilder();
        description.Append(action.ActionName)
            .Append(" [")
            .Append(action.GetType().Name)
            .Append("] Cost=")
            .Append(action.Cost.ActionCount)
            .Append("A/")
            .Append(action.Cost.Stamina)
            .Append("STM");

        if (declarationDetails && action is WeaponAction weaponAction && weaponAction.Weapon != null)
        {
            description.Append(" Weapon=")
                .Append(weaponAction.Weapon.WeaponName);
        }

        if (declarationDetails && action is BagAction bagAction && bagAction.WeaponHands != null)
        {
            description.Append(" Hands=")
                .Append(string.Join(", ", bagAction.WeaponHands
                    .OrderBy(entry => entry.Key?.WeaponName)
                    .Select(entry => $"{entry.Key?.WeaponName ?? "Unknown"}:{entry.Value}")));
        }

        if (action is Movement movement)
        {
            description.Append(" Destination=").Append(movement.Destination);
            if (declarationDetails && movement.path != null && movement.path.Count > 0)
            {
                description.Append(" Path=")
                    .Append(string.Join(" -> ", movement.path.Select(space => space.ToString())));
            }
        }

        if (action is SingleTarget targeting && targeting.Target != null)
        {
            description.Append(" Target=")
                .Append(targeting.Target.GetType().Name)
                .Append('@')
                .Append(targeting.Target.BoardPosition);
        }

        if (declarationDetails)
        {
            if (action.Cost.BlockFocus != 0)
                description.Append(" BlockFocus=").Append(action.Cost.BlockFocus);
            if (action.Cost.DodgeFocus != 0)
                description.Append(" DodgeFocus=").Append(action.Cost.DodgeFocus);
            if (action.Cost.ParryFocus != 0)
                description.Append(" ParryFocus=").Append(action.Cost.ParryFocus);
        }

        return description.ToString();
    }
}
