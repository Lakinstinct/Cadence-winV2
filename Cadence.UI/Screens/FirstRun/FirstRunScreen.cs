using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.FirstRun;
using Cadence.DesignSystem.Geometry;
using Cadence.Platform;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Cadence.UI.Screens.FirstRun;

/// <summary>
/// First run as the app shows it: the card, the facts read from the machine, and the answers to the card's own actions.
///
/// All of it lives here rather than in the window so the whole screen compiles and is reviewed with the rest of the design
/// system. The window's part is one line: show this, and open the day when it says it finished.
/// </summary>
public sealed class FirstRunScreen : UserControl
{
    private readonly FirstRunHost _host;
    private readonly FirstRunView _view;

    public FirstRunScreen(ICadenceBridge bridge, Func<DataFolders> folders)
    {
        _host = new FirstRunHost(bridge, folders);
        _view = new FirstRunView();

        _view.Copied += step =>
        {
            var text = step == FirstRunStep.ClaudeCode
                ? FirstRunFlow.ClaudeCodeCommand
                : FirstRunFlow.ImportCommand(_host.Map);
            if (text is { Length: > 0 }) FirstRunHost.Copy(text);
        };
        _view.OpenAtLoginChanged += on => _ = SetOpenAtLoginAsync(on);
        _view.ApproveGitHub += () => _ = ApproveAsync();
        _view.Finished += () => Finished?.Invoke();

        Content = new Border
        {
            Padding = new Thickness(CadenceSpace.WindowContent),
            Background = CadenceTheme.Current.Brush(CadenceColor.Canvas),
            Child = _view,
        };

        _ = LoadAsync();
    }

    /// <summary>The person reached the end of the last step. The app records it and opens the day.</summary>
    public event Action? Finished;

    /// <summary>The card, for a host that wants to say what it is showing.</summary>
    public FirstRunView View => _view;

    /// <summary>
    /// Reads the facts once the card is up. A read that fails leaves the card as it drew with nothing: every step still
    /// works, and the folder and the encryption line say they could not be read rather than showing an invented value.
    /// </summary>
    public async Task LoadAsync()
    {
        try
        {
            _view.Update(await _host.LoadAsync());
        }
        catch (Exception failure) when (failure is InvalidOperationException or TimeoutException)
        {
            // The view keeps its own answer for every fact it could not be given.
        }
    }

    /// <summary>Approves the GitHub command the step is showing, then draws the answer it got.</summary>
    private async Task ApproveAsync()
    {
        var facts = await _host.LoadAsync();
        if (facts.GitHub is not { } offer) return;

        var problem = await _host.ApproveGitHubAsync(offer);
        _view.Update(problem is null ? facts with { GitHub = offer with { Approved = true } } : facts with { GitHubProblem = problem });
    }

    /// <summary>
    /// Switches the logon task off the UI thread, then reads it back. A write that failed would otherwise leave a switch
    /// showing something that is not true, so the state is read again and the card redrawn with what Windows says.
    /// </summary>
    private async Task SetOpenAtLoginAsync(bool on)
    {
        var problem = await Task.Run(() => _host.SetOpenAtLogin(on));
        if (problem is not null) LastProblem?.Invoke($"the login item was not changed: {problem}");
        await LoadAsync();
    }

    /// <summary>What went wrong where the card cannot say it, for the app's log.</summary>
    public event Action<string>? LastProblem;
}
