using System;
using System.Collections.Generic;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;

namespace Companionship.Adapters;

/// <summary>Her toasts through Exiled's Toolkit, each one behind its [Toasts] setting.</summary>
public sealed class CompanionToasts
{
    private readonly ISettings _settings;
    private readonly Action<string> _log;
    private readonly NeedsSeen _seen = new();

    public CompanionToasts(ISettings settings, Action<string> log)
    {
        _settings = settings;
        _log = log;
    }

    /// <summary>Something she made or picked went in a shopping bag. Why is the reason, in the game's language.</summary>
    public void Bag(string what, string why, string icon)
    {
        if (!_settings.IsOn(Settings.ToastBag)) return;

        Show(new ToastRequest(Source, PickerTexts.BagToast.Say(IsChinese, what)) { Body = why, Icon = icon, Kind = ToastKind.Warning });
    }

    /// <summary>
    /// Toasts each Needs you card that wasn't there last time. Call it with the whole list every time it is built, even
    /// with the toast off, so turning it on later doesn't toast every card at once. A click opens the card's tab.
    /// </summary>
    public void NeedsYou(IReadOnlyList<Need> now, Action<string> openTab)
    {
        var fresh = _seen.New(now);

        if (!_settings.IsOn(Settings.ToastNeedsYou)) return;

        foreach (var need in fresh)
        {
            var tab = need.Item.Tab;

            Show(new ToastRequest(Source, need.Item.Title)
            {
                Body = need.Item.Text,
                Icon = need.Item.Icon,
                Kind = ToastKind.Warning,
                Key = "companionship:" + need.Key,
                OnClick = () => openTab(tab),
            });
        }
    }

    /// <summary>She finished a job. Job is its name in the game's language.</summary>
    public void JobDone(string job, string icon)
    {
        if (!_settings.IsOn(Settings.ToastJobDone)) return;

        Show(new ToastRequest(Source, PickerTexts.JobDoneToast.Say(IsChinese, job)) { Icon = icon, Kind = ToastKind.Success });
    }

    /// <summary>You asked her to do something next. There is no setting for this one: you just clicked it.</summary>
    public void AskedNext(string what) =>
        Show(new ToastRequest(Source, PickerTexts.AskedNextToast.Say(IsChinese, what)));

    private static bool IsChinese => GameLanguage.IsChinese();

    private static string Source => PickerTexts.Source.Pick(IsChinese);

    private void Show(ToastRequest request)
    {
        if (Toasts.Show(request).IsNone) _log("a toast was not shown: " + request.Title);
    }
}
