using Companionship.Core;
using ExiledToolkit.Kit;

namespace Companionship.Adapters;

/// <summary>
/// Ties the page to her work and the settings. PanelRefresh says when the open panel gets a new view: on the frame
/// after her work changes, a setting changes, the panel opens or the page reloads, and every couple of seconds for her
/// bars and the clock, since the game sends no event when they change. While the panel and the click menu are both
/// closed, nothing is read.
/// </summary>
internal sealed class CompanionSession
{
    private readonly CompanionPage _page;
    private readonly CompanionWork _work;
    private readonly PanelData _data;
    private readonly SettingsBinding _settings;
    private readonly PanelRefresh _refresh = new();

    public CompanionSession(CompanionPage page, CompanionWork work, PanelData data, SettingsBinding settings)
    {
        _page = page;
        _work = work;
        _data = data;
        _settings = settings;
    }

    public void Hook()
    {
        _page.Command += OnCommand;
        _work.Changed += OnWorkChanged;
        _settings.Changed += OnSettingChanged;
        HerClick.Clicked += OnHerClicked;
        ApplyPanel();
    }

    /// <summary>Main thread, once a frame.</summary>
    public void Update()
    {
        var now = Clock.Now;

        _page.Update(now);

        // A bool the map load and battle start hooks set. SetLive sends to the page only when it changes.
        _page.SetLive(GameCompanion.IsHomeLoaded);

        var due = _refresh.Due(now, _page.IsOpen || _page.IsMenuOpen);

        if (due.Show) _page.Show(_data.Build(due.Slow));
    }

    /// <summary>Opens the panel on a tab, for a Needs you toast.</summary>
    public void Open(string tab)
    {
        Show();
        _page.Open(tab);
    }

    /// <summary>A full view now, for a call that needs it before it opens the panel or the menu.</summary>
    private void Show()
    {
        _page.Show(_data.Build(slow: true));
        _refresh.Built(Clock.Now, wasSlow: true);
    }

    private void OnCommand(PageCommand command)
    {
        switch (command)
        {
            case PageCommand.Ready:
                _data.Forget();
                _refresh.Changed();
                break;
            case PageCommand.Set set:
                // The page already shows the new value, so it gets a view back even when the setting stayed as it was.
                _settings.TrySet(set.Setting.Section, set.Setting.Key, set.Value);
                _page.ForgetView();
                _refresh.Changed();
                break;
            case PageCommand.DoNow doNow:
                _work.DoNow(doNow.Key);
                break;
            case PageCommand.Skip skip:
                _work.Skip(skip.Key);
                break;
            case PageCommand.Unskip unskip:
                _work.Unskip(unskip.Key);
                break;
            case PageCommand.Cook cook:
                _work.Cook(cook.Stat);
                break;
            case PageCommand.Ask ask:
                _work.Ask(ask.Kind);
                break;
            case PageCommand.Pause pause:
                _work.Pause(pause.For);
                break;
            case PageCommand.Resume:
                _work.Resume();
                break;
            case PageCommand.AskMoveIn:
                // The question is the game's event window, so the panel gets out of its way.
                if (NeighborOffer.Ask()) _page.Close();
                break;
        }
    }

    private void OnWorkChanged()
    {
        _page.SetBadge(_work.Needs.Count);
        _refresh.Changed();
    }

    private void OnSettingChanged(Setting setting)
    {
        if (setting == Settings.Model) GameCompanion.ApplyModel();

        if (setting == Settings.PanelHotkey || setting == Settings.PanelShowButton || setting == Settings.PanelShowBadge) ApplyPanel();

        _refresh.Changed();
    }

    private void OnHerClicked()
    {
        Show();
        _page.OpenMenu(_work.Menu());
    }

    private void ApplyPanel() =>
        _page.ApplyPanel(_settings.IsOn(Settings.PanelShowButton), _settings.IsOn(Settings.PanelShowBadge), _settings.Key(Settings.PanelHotkey).ToString());
}
