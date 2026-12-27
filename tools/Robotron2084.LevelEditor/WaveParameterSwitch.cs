namespace Robotron2084.LevelEditor;

/// <summary>A switch that has to be on before another value of the same wave can be changed.</summary>
/// <param name="SwitchName">The switch's name in the file.</param>
/// <param name="ParameterName">The name of the value it allows.</param>
/// <param name="TextWhenOff">What the value is while the switch is off.</param>
public sealed record WaveParameterSwitch(string SwitchName, string ParameterName, string TextWhenOff);
