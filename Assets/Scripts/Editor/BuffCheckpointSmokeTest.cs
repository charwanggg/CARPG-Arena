using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class BuffCheckpointSmokeTest
{
    private const string MenuPath = "CARPG/Test Buff Checkpoint";

    [MenuItem(MenuPath, true)]
    private static bool CanRun() => EditorApplication.isPlaying;

    [MenuItem(MenuPath)]
    private static void Run()
    {
        DuelManager duel = DuelManager.Instance;
        if (duel == null || duel.TurnActors == null || duel.RoundNumber < 1)
            throw new InvalidOperationException("Start a duel before testing a buff checkpoint.");

        Actor hero = duel.TurnActors.FirstOrDefault(actor =>
            actor != null && actor.Buffs.Any(buff => buff is InnerFlameBuff));
        if (hero == null)
            throw new InvalidOperationException("Apply Inner Flame and run the test while it is active.");

        InnerFlameBuff original = hero.Buffs.OfType<InnerFlameBuff>().Single();
        GameState state = GameState.GetCurrentGameState(checkpointId: 0);
        byte[] bytes = GameStateCodec.Encode(state);
        GameState decoded = GameStateCodec.Decode(bytes);
        if (!bytes.SequenceEqual(GameStateCodec.Encode(decoded)))
            throw new InvalidOperationException("The re-encoded checkpoint differs from the original bytes.");

        ActorSnapshot actorSnapshot = decoded.FindSnapshot(hero.DuelID.Value)
            ?? throw new InvalidOperationException("The checkpoint is missing the hero with Inner Flame.");
        InnerFlameBuff rebuilt = actorSnapshot.Buffs
            .Select(buff => BuffRegistry.CreateFromSnapshot(buff, hero.Inventory))
            .OfType<InnerFlameBuff>().Single();

        float bonus = rebuilt.getModifierOfType(BuffType.DamageBonus);
        if (rebuilt.Duration.Unit != original.Duration.Unit ||
            rebuilt.Duration.Remaining != original.Duration.Remaining ||
            bonus != original.getModifierOfType(BuffType.DamageBonus))
            throw new InvalidOperationException("The reconstructed Inner Flame has a different duration or damage bonus.");

        Debug.Log($"Buff checkpoint passed ({bytes.Length} bytes). " +
            $"Inner Flame has {rebuilt.Duration.Remaining} rounds left and a {bonus:P0} damage bonus.");
    }
}
