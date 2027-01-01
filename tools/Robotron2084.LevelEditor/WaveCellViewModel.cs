using System.Collections;
using System.ComponentModel;
using System.Globalization;
using Robotron2084.Waves.Models;

namespace Robotron2084.LevelEditor;

/// <summary>One value on the screen: what has been typed, which may not be a value at all, and what is wrong with it.</summary>
/// <param name="waveParameter">What the value is for.</param>
/// <param name="text">The value to start with, as text.</param>
public sealed class WaveCellViewModel(WaveParameter waveParameter, string text)
    : INotifyPropertyChanged, INotifyDataErrorInfo
{
    private bool _isEnabled = true;
    private string _text = text;
    private IReadOnlyList<string> _waveProblems = [];

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <inheritdoc />
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>The value's name in the file.</summary>
    public string Name => waveParameter.Name;

    /// <summary>What the value is called on the screen.</summary>
    public string Label => waveParameter.Text.Label;

    /// <summary>What the value does, for its tooltip.</summary>
    public string Description => waveParameter.Text.Description;

    /// <summary>How low and how high the value may go, in words, or nothing when it is not a number.</summary>
    public string LimitText { get; } = GetLimitText(waveParameter.WaveLimit);

    /// <summary>Whether the value can be changed.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value)
                return;

            _isEnabled = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnabled)));
        }
    }

    /// <summary>What has been typed.</summary>
    public string Text
    {
        get => _text;
        set
        {
            if (_text == value)
                return;

            _text = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Text)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Checked)));
            RaiseErrorsChanged();
        }
    }

    /// <summary>Whether a switch is on. It is another view of <see cref="Text" />, for a check box.</summary>
    public bool Checked
    {
        get => _text == bool.TrueString;
        set => Text = value.ToString();
    }

    /// <inheritdoc />
    public bool HasErrors => GetProblem() is not null || _waveProblems.Count > 0;

    /// <inheritdoc />
    public IEnumerable GetErrors(string? propertyName)
    {
        if (GetProblem() is { } problem)
            return new[] { problem };

        return _waveProblems;
    }

    /// <summary>Gets the value that has been typed.</summary>
    /// <returns>The value, or null when what has been typed is not one, or is empty.</returns>
    public object? GetValue()
    {
        return ParseValue(_text);
    }

    /// <summary>Gets what stops a copied value being pasted over this one: it is of another kind, such as a number for the shape of an electrode.</summary>
    /// <remarks>A number that is too high or too low is not stopped. It is marked, as it is when it is typed.</remarks>
    /// <param name="text">The copied value.</param>
    /// <returns>A sentence, or null when it can be pasted.</returns>
    public string? GetPasteProblem(string text)
    {
        if (ParseValue(waveParameter.GetSameSpelling(text)) is null)
            return $"\"{text}\" cannot be pasted into {Label}, which must be {GetValueDescription()}.";

        return null;
    }

    /// <summary>Changes the value to a copied one.</summary>
    /// <param name="text">The copied value. It must be of the right kind (<see cref="GetPasteProblem" />).</param>
    public void Paste(string text)
    {
        Text = waveParameter.GetSameSpelling(text);
    }

    /// <summary>Gets what is wrong with the value on its own, whatever the rest of the wave is.</summary>
    /// <returns>A sentence, or null when nothing is wrong.</returns>
    public string? GetProblem()
    {
        var value = GetValue();
        if (value is null)
            return $"{Label} is \"{_text}\", which is not {GetValueDescription()}.";

        if (value is int number && waveParameter.WaveLimit is { } limit)
            return limit.GetProblem(Label, number);

        return null;
    }

    /// <summary>Marks the value with what is wrong with the wave it is part of, when it is one of the values at fault.</summary>
    /// <param name="problems">The problems, or none.</param>
    public void SetWaveProblems(IReadOnlyList<string> problems)
    {
        if (_waveProblems.SequenceEqual(problems))
            return;

        _waveProblems = problems;
        RaiseErrorsChanged();
    }

    private object? ParseValue(string text)
    {
        if (waveParameter.ValueType == typeof(int))
            return ParseWholeNumber(text);

        if (waveParameter.ValueType == typeof(bool))
            return ParseSwitch(text);

        return Enum.IsDefined(waveParameter.ValueType, text) ? Enum.Parse(waveParameter.ValueType, text) : null;
    }

    private static int? ParseWholeNumber(string text)
    {
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null;
    }

    private static bool? ParseSwitch(string text)
    {
        return bool.TryParse(text, out var isOn) ? isOn : null;
    }

    /// <summary>Gets the words for the kind of value that is wanted.</summary>
    private string GetValueDescription()
    {
        if (waveParameter.ValueType == typeof(int))
            return "a whole number";

        return $"one of {string.Join(", ", waveParameter.ValueType.IsEnum ? Enum.GetNames(waveParameter.ValueType) : [bool.TrueString, bool.FalseString])}";
    }

    private static string GetLimitText(WaveLimit? waveLimit)
    {
        if (waveLimit is { } limit)
            return $"from {limit.Minimum} to {limit.Maximum}";

        return "";
    }

    private void RaiseErrorsChanged()
    {
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Text)));
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Checked)));
    }
}
