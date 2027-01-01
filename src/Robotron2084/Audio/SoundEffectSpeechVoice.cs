using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Robotron2084.Audio.Models;
using Robotron2084.Tuning;

namespace Robotron2084.Audio;

/// <summary>Speaks lines from the content pipeline, on its own <see cref="SoundEffectInstance" />, apart from the sound board.</summary>
/// <remarks>
///     <list type="bullet">
///         <item>Port only: the arcade has no speech sound chip, so this is not in the arcade game.</item>
///         <item>
///             A line is a sound file in a folder of <c>Content/Speech/</c> (<see cref="SpeechFolders" />). The pipeline builds it, and
///             <see cref="SpeechLinePaths" /> lists them. A line's name is the file's name without the extension, in
///             capitals.
///         </item>
///         <item>A line that has no file is skipped: the voice does not speak and is free for the next line.</item>
///         <item>The voice is not played through the sound board, so nothing sent to the board can stop it.</item>
///     </list>
/// </remarks>
public sealed class SoundEffectSpeechVoice : ISpeechVoice, IDisposable
{
    /// <summary>The extension of a file the content pipeline built.</summary>
    private const string BuiltFileExtension = ".xnb";

    private readonly Dictionary<string, SpeechFolderParams> _foldersByLineName = [];

    /// <summary>The lines with their silence cut off, which this voice made itself and so must free.</summary>
    private readonly List<SoundEffect> _ownSoundEffects = [];

    private readonly Dictionary<string, SoundEffect> _soundEffectsByLineName = [];
    private SoundEffectInstance? _soundEffectInstance;

    /// <summary>
    ///     Loads the speech lines the pipeline built in some of the folders. Each Berzerk word has the silence around it cut
    ///     off, so the words of a sentence follow each other closely, as the arcade's speech chip says them.
    /// </summary>
    /// <param name="contentManager">The content manager that loads the built files.</param>
    /// <param name="folders">The folders whose lines this voice can say.</param>
    /// <exception cref="NoAudioHardwareException">The computer has no sound output.</exception>
    /// <exception cref="InvalidDataException">The built file of a line that has its silence cut off cannot be read.</exception>
    public SoundEffectSpeechVoice(ContentManager contentManager, IReadOnlyList<SpeechFolderParams> folders)
    {
        foreach (var folder in folders)
            LoadFolder(contentManager, folder);
    }

    /// <summary>Stops the voice and frees the lines it made itself. The content manager frees the others.</summary>
    public void Dispose()
    {
        _soundEffectInstance?.Dispose();
        foreach (var soundEffect in _ownSoundEffects)
            soundEffect.Dispose();
    }

    /// <inheritdoc />
    public bool IsSpeaking()
    {
        return _soundEffectInstance?.State is SoundState.Playing or SoundState.Paused;
    }

    /// <inheritdoc />
    public void Pause()
    {
        if (_soundEffectInstance?.State == SoundState.Playing)
            _soundEffectInstance.Pause();
    }

    /// <inheritdoc />
    public void Resume()
    {
        if (_soundEffectInstance?.State == SoundState.Paused)
            _soundEffectInstance.Resume();
    }

    /// <inheritdoc />
    public void Speak(string lineName, float pitchOctaves, float volumeShare)
    {
        var hasLine = _soundEffectsByLineName.TryGetValue(lineName.ToUpperInvariant(), out var soundEffect);
        if (!hasLine || soundEffect is null)
            return;

        _soundEffectInstance?.Dispose();
        _soundEffectInstance = soundEffect.CreateInstance();
        _soundEffectInstance.Volume = SoundTuning.SpeechVolume * GetSettingVolumeShare(lineName) * volumeShare;
        _soundEffectInstance.Pitch = pitchOctaves;
        _soundEffectInstance.Play();
    }

    /// <inheritdoc />
    public void Stop()
    {
        _soundEffectInstance?.Stop();
    }

    /// <summary>Gets how loud a line's folder is set to be.</summary>
    private float GetSettingVolumeShare(string lineName)
    {
        return _foldersByLineName[lineName.ToUpperInvariant()].GetVolumeShare();
    }

    /// <summary>Loads every spoken line in one folder, and keeps each by its name in capitals.</summary>
    /// <param name="contentManager">Loads the lines.</param>
    /// <param name="folder">The folder, and how its lines are played.</param>
    private void LoadFolder(ContentManager contentManager, SpeechFolderParams folder)
    {
        foreach (var linePath in SpeechFolders.GetLinePaths(folder.Folder))
        {
            var lineName = Path.GetFileName(linePath).ToUpperInvariant();
            _foldersByLineName[lineName] = folder;
            _soundEffectsByLineName[lineName] = CreateSoundEffect(contentManager, linePath, folder);
        }
    }

    /// <summary>Loads one spoken line, without its silence if its folder asks for that.</summary>
    /// <param name="contentManager">Loads the line.</param>
    /// <param name="linePath">The line's content path.</param>
    /// <param name="folder">The folder the line is in.</param>
    /// <returns>The line, ready to play.</returns>
    private SoundEffect CreateSoundEffect(ContentManager contentManager, string linePath, SpeechFolderParams folder)
    {
        return folder.IsSilenceCutOff
            ? CreateTrimmedSoundEffect(contentManager, linePath, folder.Gain)
            : contentManager.Load<SoundEffect>(linePath);
    }

    /// <summary>Makes a line from its built file, with the silence around it cut off, and as many times louder as asked.</summary>
    /// <param name="contentManager">The content manager, whose folder holds the built files.</param>
    /// <param name="linePath">The line's path in that folder, without the extension.</param>
    /// <param name="gain">How many times louder than it was recorded to make the line.</param>
    /// <returns>The line, which this voice frees.</returns>
    /// <exception cref="InvalidDataException">The built file cannot be read.</exception>
    private SoundEffect CreateTrimmedSoundEffect(ContentManager contentManager, string linePath, float gain)
    {
        PcmSound pcmSound;
        using (var stream = TitleContainer.OpenStream(Path.Combine(contentManager.RootDirectory, linePath + BuiltFileExtension)))
        {
            pcmSound = XnbSoundEffectReader.Read(stream)
                .GetTrimmed(SoundTuning.BerzerkWordSilenceLevel, SoundTuning.BerzerkWordSilenceMarginMilliseconds);
        }

        if (gain > 1f)
            pcmSound = pcmSound.GetAmplified(gain);

        SoundEffect soundEffect = new(pcmSound.Samples, pcmSound.SampleRate, pcmSound.Channels);
        _ownSoundEffects.Add(soundEffect);
        return soundEffect;
    }
}
