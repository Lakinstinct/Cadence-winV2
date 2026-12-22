using Cadence.DesignSystem.Sound;
using Windows.Media.Core;
using Windows.Media.Playback;

namespace Cadence.UI.Sound;

/// <summary>
/// Plays the six sounds (docs/SPEC.md section 5.6), one player per sound, each loaded once from the app's Sounds folder.
///
/// Whether a sound plays at all is <see cref="SoundPolicy"/>'s answer, and the volume is its number. A file that is missing
/// or unreadable leaves that sound silent rather than throwing: a sound is a courtesy, never a step in the work.
///
/// The Mac also checks the output is not muted and stays silent when it is. This side does not: a muted output plays into
/// nothing by itself, and reading Windows' mute state means Core Audio calls this build has no reason to make. The one thing
/// that check would buy is a false return, and nothing acts on it.
/// </summary>
public sealed class SoundPlayer : IDisposable
{
    private readonly Dictionary<CadenceSound, MediaPlayer> _players = [];
    private readonly Func<SoundSettings> _settings;

    public SoundPlayer(string folder, Func<SoundSettings> settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));

        foreach (var sound in SoundPolicy.All)
        {
            var path = Path.Combine(folder, SoundPolicy.FileStem(sound) + ".wav");
            if (!File.Exists(path)) continue;
            var player = new MediaPlayer { AudioCategory = MediaPlayerAudioCategory.Media, CommandManager = { IsEnabled = false } };
            player.Source = MediaSource.CreateFromUri(new Uri(path));
            _players[sound] = player;
        }
    }

    /// <summary>The sounds whose files were found. A level with nothing loaded is a level nothing obeys.</summary>
    public IReadOnlyCollection<CadenceSound> Loaded => _players.Keys;

    /// <summary>The folder the app's own sounds live in: <c>Assets\Sounds</c> beside the executable.</summary>
    public static string DefaultFolder => Path.Combine(AppContext.BaseDirectory, "Assets", "Sounds");

    /// <summary>Plays <paramref name="sound"/> if the level allows it and its file loaded. Returns whether it started.</summary>
    public bool Play(CadenceSound sound)
    {
        if (!_players.TryGetValue(sound, out var player)) return false;
        if (SoundPolicy.Volume(sound, _settings()) is not { } volume) return false;

        player.Volume = volume;
        // From the beginning: a cue pressed twice in a row should sound twice, not continue where it stopped.
        player.PlaybackSession.Position = TimeSpan.Zero;
        player.Play();
        return true;
    }

    public void Dispose()
    {
        foreach (var player in _players.Values)
        {
            player.Dispose();
        }
        _players.Clear();
    }
}
