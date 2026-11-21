using Companionship.Core;
using UnityEngine;

namespace Companionship.Adapters;

/// <summary>
/// Ties the page to her work and the settings. The panel gets a fresh view when her work changes, a setting changes,
/// the panel opens or the page reloads. While the panel or the click menu is open it also gets one every couple of
/// seconds, since her hunger, tiredness and mood drain and the clock moves, and the game raises no event for those.
/// While both are closed, nothing is read.
/// </summary>
internal sealed class CompanionSession
{
    private const float OpenRefreshSeconds = 2f;

    private readonly CompanionPage _page;
    private readonly CompanionWork _work;
    private readonly PanelData _data;
    private readonly SettingsBinding _settings;
    private float _nextRefresh;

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
        var now = Time.unscaledTime;

        _page.Update(now);
        _page.SetLive(GameCompanion.IsHomeLoaded);

        if (!_page.IsOpen && !_page.IsMenuOpen || now < _nextRefresh) return;

        _nextRefresh = now + OpenRefreshSeconds;
        Show();
    }

    /// <summary>Opens the panel on a tab, for a Needs you toast.</summary>
    public void Open(string tab)
    {
        Show();
        _page.Open(tab);
    }

    private void Show() => _page.Show(_data.Build());

    private void OnCommand(PageCommand command)
    {
        switch (command)
        {
            case PageCommand.Toggle or PageCommand.Open or PageCommand.Ready:
                if (_page.IsOpen || _page.IsMenuOpen) Show();
                break;
            case PageCommand.Set set:
                _settings.TrySet(set.Setting.Section, set.Setting.Key, set.Value);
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
        }
    }

    private void OnWorkChanged()
    {
        _page.SetBadge(_work.Needs.Count);

        if (_page.IsOpen || _page.IsMenuOpen) Show();
    }

    private void OnSettingChanged(Setting setting)
    {
        if (setting == Settings.Model) GameCompanion.ApplyModel();

        if (setting == Settings.PanelHotkey || setting == Settings.PanelShowButton || setting == Settings.PanelShowBadge) ApplyPanel();

        if (_page.IsOpen) Show();
    }

    private void OnHerClicked()
    {
        Show();
        _page.OpenMenu(_work.Menu());
    }

    private void ApplyPanel() =>
        _page.ApplyPanel(_settings.IsOn(Settings.PanelShowButton), _settings.IsOn(Settings.PanelShowBadge), _settings.Key(Settings.PanelHotkey).ToString());
}
