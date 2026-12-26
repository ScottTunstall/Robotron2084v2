namespace Robotron2084.Audio.Models;

/// <summary>A folder of speech lines for a voice to load, and how its lines are played. Port only.</summary>
/// <param name="Folder">The folder under <c>Content/Speech/</c>: one of <see cref="SpeechFolders" />.</param>
/// <param name="GetVolumeShare">Gets how loud the folder's lines are set to play, from 0 (silent) to 1.</param>
/// <param name="IsSilenceCutOff">Whether the silence around each line is cut off, so that it is heard as soon as it is asked for.</param>
/// <param name="Gain">How many times louder than it was recorded each line is made. Only used when the silence is cut off.</param>
public sealed record SpeechFolderParams(string Folder, Func<float> GetVolumeShare, bool IsSilenceCutOff, float Gain = 1f);
