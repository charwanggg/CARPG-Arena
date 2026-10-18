using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed class SpawnEvent : IResolvable, SpecialCameraRule
{
    public readonly struct Entry
    {
        public IBoardEntity Entity { get; }
        public Vector2Int BoardPosition { get; }

        public Entry(IBoardEntity entity, Vector2Int boardPosition)
        {
            Entity = entity;
            BoardPosition = boardPosition;
        }
    }

    private readonly Entry[] entries;
    public IReadOnlyList<Entry> Entries => entries;

    public List<Vector3> CriticalLocations => entries.Select(entry => BattleField.Instance.BoardToWorldSpace(entry.BoardPosition)).ToList();

    public SpawnEvent(IEnumerable<Entry> entries)
    {
        this.entries = entries.ToArray();
    }

    public IEnumerator ResolveCoroutine
    {
        get
        {
            yield return new WaitForSeconds(0.3f);
            foreach (Entry entry in entries)
            {
                if (entry.Entity == null) continue;
                if (entry.Entity is Component component && component == null) continue;

                entry.Entity.VisuallySpawn();
                yield return new WaitForSeconds(0.3f);
            }
            yield return new WaitForSeconds(0.1f);
        }
    }
}
