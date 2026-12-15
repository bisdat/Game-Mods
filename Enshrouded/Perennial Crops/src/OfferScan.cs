using System;
using System.Collections.Generic;

namespace PerennialCrops;

// One snapshot for the whole server. Only IDs survive a tick. Positions, offers and crop state
// must be read on the tick that decides whether to write.
internal sealed class OfferScan<T>
{
    public const int PerStep = 256;
    private IReadOnlyList<T> _ids = Array.Empty<T>();
    private int _next;
    private long _renewAt;
    private int _writesLeft;

    // A long pass keeps its cursor when the write allowance renews. An early finish
    // waits for the next window before taking another snapshot.
    public bool Due(long now)
    {
        if (now < _renewAt)
        {
            return Active && _writesLeft > 0;
        }
        _renewAt = now + 1_000;
        _writesLeft = 16;
        return true;
    }

    public bool Active => _next < _ids.Count;

    public void Start(IReadOnlyList<T> ids)
    {
        _ids = ids;
        _next = 0;
    }

    public void Clear()
    {
        Start(Array.Empty<T>());
        _renewAt = 0;
        _writesLeft = 0;
    }

    public void Step(Func<T, bool> tryRewrite)
    {
        for (int checkedIds = 0; Active && checkedIds < PerStep && _writesLeft > 0; checkedIds++)
        {
            if (tryRewrite(_ids[_next++]))
            {
                _writesLeft--;
            }
        }
        if (!Active)
        {
            Start(Array.Empty<T>());
        }
    }
}

internal static class OfferRange
{
    public static bool Contains(Point3 center, Point3 at, double half, double vertical) =>
        Math.Abs(at.X - center.X) <= half && Math.Abs(at.Y - center.Y) <= vertical && Math.Abs(at.Z - center.Z) <= half;

    public static bool NearPlayer(List<Point3> players, Point3 at, double half)
    {
        foreach (Point3 center in players)
        {
            if (Contains(center, at, half, half))
            {
                return true;
            }
        }
        return false;
    }
}
