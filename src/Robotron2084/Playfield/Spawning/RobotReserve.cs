using Robotron2084.Entities;

namespace Robotron2084.Playfield.Spawning;

/// <summary>
///     The robots a two-player simultaneous wave holds back to let in through the doors in its walls, by kind (port only,
///     notes §157).
/// </summary>
public sealed class RobotReserve
{
    private readonly Dictionary<EnemyKind, int> _counts;

    /// <summary>Makes the reserve.</summary>
    /// <param name="counts">How many of each kind are held back, or null for none.</param>
    public RobotReserve(IReadOnlyDictionary<EnemyKind, int>? counts)
    {
        _counts = (counts ?? new Dictionary<EnemyKind, int>())
            .Where(pair => pair.Value > 0)
            .ToDictionary(pair => pair.Key, pair => pair.Value);
    }

    /// <summary>Takes robots out of the reserve, one of each kind listed as many times as it is listed.</summary>
    /// <param name="robots">The robots, by kind.</param>
    /// <exception cref="InvalidOperationException">A kind is listed more times than the reserve holds.</exception>
    public void Remove(IEnumerable<EnemyKind> robots)
    {
        foreach (var kind in robots)
            RemoveOne(kind);
    }

    /// <summary>Gets how many of each kind are still held back. Kinds with none left are left out.</summary>
    public IReadOnlyDictionary<EnemyKind, int> GetCounts()
    {
        return new Dictionary<EnemyKind, int>(_counts);
    }

    /// <summary>
    ///     Gets a batch of robots picked at random from the reserve, each kind as likely as its share of what is left. It does
    ///     not take them out (<see cref="Remove" />).
    /// </summary>
    /// <param name="maxCount">The most robots in the batch. There are fewer when the reserve holds fewer.</param>
    /// <param name="random">Where the random numbers come from.</param>
    public IReadOnlyList<EnemyKind> GetRandomBatch(int maxCount, Random random)
    {
        var left = new Dictionary<EnemyKind, int>(_counts);
        var batch = new List<EnemyKind>();
        while (batch.Count < maxCount && left.Count > 0)
        {
            var kind = GetRandomKind(left, random);
            batch.Add(kind);
            left[kind]--;
            if (left[kind] == 0)
                left.Remove(kind);
        }

        return batch;
    }

    /// <summary>Gets how many robots are still held back, of every kind.</summary>
    public int GetTotal()
    {
        return _counts.Values.Sum();
    }

    /// <summary>Says whether no robot is held back.</summary>
    public bool IsEmpty()
    {
        return _counts.Count == 0;
    }

    private void RemoveOne(EnemyKind kind)
    {
        if (!_counts.TryGetValue(kind, out var count))
            throw new InvalidOperationException($"The reserve holds no {kind}.");

        if (count == 1)
            _counts.Remove(kind);
        else
            _counts[kind] = count - 1;
    }

    /// <summary>Gets a kind picked at random, each as likely as its count, going through the kinds in their own order.</summary>
    /// <param name="counts">How many of each kind there are. None is 0.</param>
    /// <param name="random">Where the random numbers come from.</param>
    private static EnemyKind GetRandomKind(Dictionary<EnemyKind, int> counts, Random random)
    {
        var roll = random.Next(counts.Values.Sum());
        foreach (var (kind, count) in counts.OrderBy(pair => pair.Key))
        {
            if (roll < count)
                return kind;

            roll -= count;
        }

        throw new InvalidOperationException("The roll was past the last kind.");
    }
}
