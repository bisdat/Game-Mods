using System;
using System.Collections.Generic;

namespace PerennialCrops;

internal sealed class PendingHits
{
    private const int AttemptsPerStep = 8;
    private readonly Queue<(uint Player, uint Root, uint Target)> _queue = new();
    private readonly HashSet<uint> _targets = new();

    public bool Enqueue(uint player, uint root, uint target)
    {
        if (!_targets.Add(target))
        {
            return false;
        }
        _queue.Enqueue((player, root, target));
        return true;
    }

    public void DispatchStep(Action<uint, uint> hit)
    {
        for (int attempt = 0; attempt < AttemptsPerStep && _queue.TryDequeue(out var next); attempt++)
        {
            _targets.Remove(next.Target);
            hit(next.Player, next.Root);
        }
    }

    public void Clear()
    {
        _queue.Clear();
        _targets.Clear();
    }
}
