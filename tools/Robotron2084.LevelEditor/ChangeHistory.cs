using System.Collections.Immutable;

namespace Robotron2084.LevelEditor;

/// <summary>Every change since the tables were loaded, so that each can be undone and redone. There is no limit to how many.</summary>
/// <remarks>It keeps what every tab held after each change, and not what the change did, so any kind of change can be undone.</remarks>
/// <param name="firstState">Every tab as it was loaded.</param>
public sealed class ChangeHistory(ImmutableArray<WaveTableState> firstState)
{
    /// <summary>The tabs as they were loaded, then as they were after each change, with the ones that have been undone at the end.</summary>
    private readonly List<ImmutableArray<WaveTableState>> _states = [firstState];

    private int _currentIndex;

    /// <summary>The table whose number of waves to repeat is being typed, or null.</summary>
    private WaveTableViewModel? _typedWaveTable;

    /// <summary>Every tab as it is now.</summary>
    public ImmutableArray<WaveTableState> Current => _states[_currentIndex];

    /// <summary>Whether there is a change to undo.</summary>
    public bool CanUndo => _currentIndex > 0;

    /// <summary>Whether there is a change to redo.</summary>
    public bool CanRedo => _currentIndex < _states.Count - 1;

    /// <summary>Notes a change, if there is one. What had been undone can then no longer be redone.</summary>
    /// <remarks>Every key that is typed into the number of waves to repeat changes it. They count as one change until <see cref="FinishTyping" />.</remarks>
    /// <param name="state">Every tab as it now is.</param>
    public void Record(ImmutableArray<WaveTableState> state)
    {
        if (AreSame(state, Current))
            return;

        var typedWaveTable = FindTypedWaveTable(state);
        if (typedWaveTable is not null && typedWaveTable == _typedWaveTable)
            _currentIndex--;

        _states.RemoveRange(_currentIndex + 1, _states.Count - _currentIndex - 1);
        _typedWaveTable = null;
        if (AreSame(state, Current))
            return;

        _states.Add(state);
        _currentIndex++;
        _typedWaveTable = typedWaveTable;
    }

    /// <summary>Makes whatever is typed next a change of its own.</summary>
    public void FinishTyping()
    {
        _typedWaveTable = null;
    }

    /// <summary>Goes back to before the last change.</summary>
    /// <returns>Every tab as it was then.</returns>
    /// <exception cref="InvalidOperationException">There is nothing to undo (<see cref="CanUndo" />).</exception>
    public ImmutableArray<WaveTableState> Undo()
    {
        if (!CanUndo)
            throw new InvalidOperationException("There is nothing to undo.");

        return GoTo(_currentIndex - 1);
    }

    /// <summary>Goes forward to after the last change that was undone.</summary>
    /// <returns>Every tab as it was then.</returns>
    /// <exception cref="InvalidOperationException">There is nothing to redo (<see cref="CanRedo" />).</exception>
    public ImmutableArray<WaveTableState> Redo()
    {
        if (!CanRedo)
            throw new InvalidOperationException("There is nothing to redo.");

        return GoTo(_currentIndex + 1);
    }

    private ImmutableArray<WaveTableState> GoTo(int index)
    {
        FinishTyping();
        _currentIndex = index;
        return Current;
    }

    /// <summary>Finds the table whose number of waves to repeat is all that is different from now.</summary>
    /// <param name="state">Every tab after a change.</param>
    /// <returns>The table, or null when the change was something else.</returns>
    private WaveTableViewModel? FindTypedWaveTable(ImmutableArray<WaveTableState> state)
    {
        var (before, after) = Current.Zip(state).First(pair => !pair.First.Content.IsSameAs(pair.Second.Content));
        return before.WaveTable == after.WaveTable && before.Content.HasSameWavesAs(after.Content) ? after.WaveTable : null;
    }

    private static bool AreSame(ImmutableArray<WaveTableState> state, ImmutableArray<WaveTableState> otherState)
    {
        return state.Zip(otherState).All(pair => pair.First.Content.IsSameAs(pair.Second.Content));
    }
}
