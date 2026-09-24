using System;
using System.IO;
using System.Text;
using UnityEngine;

public static class ThinkingLog
{
    private static readonly object FileLock = new object();

    public static string FilePath =>
        Path.Combine(Application.persistentDataPath, "ThinkingLog.txt");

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
                File.AppendAllText(FilePath, text, Encoding.UTF8);
            }
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not write AI thinking log: {exception.Message}");
        }
    }
}

public sealed class ThinkingLogPass
{
    private readonly StringBuilder builder = new StringBuilder();
    private int candidateCount;

    internal ThinkingLogPass(Actor actor, int baselineScore)
    {
        string actorName = actor != null ? actor.name : "Unknown Actor";
        int actorId = actor?.DuelID ?? -1;

        builder.AppendLine("==================================================");
        builder.AppendLine($"{DateTime.Now:O} | {actorName} | Duel ID {actorId}");
        builder.AppendLine($"Baseline score: {baselineScore}");
        builder.AppendLine("Candidates:");
    }

    public void LogCandidate(SimpleAction candidate, int score)
    {
        candidateCount++;
        builder.Append("  ")
            .Append(candidateCount)
            .Append(". ")
            .Append(Describe(candidate))
            .Append(" | Score: ")
            .AppendLine(score.ToString());
    }

    public void Complete(SimpleAction selectedAction, int selectedScore)
    {
        if (candidateCount == 0)
        {
            builder.AppendLine("  None");
        }

        builder.Append("Selected: ")
            .Append(Describe(selectedAction))
            .Append(" | Score: ")
            .AppendLine(selectedScore.ToString());
        builder.AppendLine();

        ThinkingLog.Append(builder.ToString());
    }

    private static string Describe(SimpleAction action)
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

        if (action is Movement movement)
        {
            description.Append(" Destination=").Append(movement.Destination);
        }

        if (action is SingleTarget targeting && targeting.Target != null)
        {
            description.Append(" Target=")
                .Append(targeting.Target.GetType().Name)
                .Append('@')
                .Append(targeting.Target.BoardPosition);
        }

        return description.ToString();
    }
}
