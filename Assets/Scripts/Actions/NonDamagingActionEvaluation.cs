public static class NonDamagingActionEvaluation
{
    private const int ScorePerAction = 30;

    public static int Evaluate(ResourceCost cost)
    {
        return (int) ((cost.ActionCount * ScorePerAction + cost.Stamina) + 40);
    }
}
