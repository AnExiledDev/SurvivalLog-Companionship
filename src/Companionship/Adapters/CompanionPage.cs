using System;
using System.Globalization;
using System.Linq;
using Companionship.Core;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using UnityEngine;

namespace Companionship.Adapters;

/// <summary>
/// The mod's half in the game's web UI: page.js, run in the root document the game's pages sit in. It draws her panel
/// and the click menu, and puts the heart button in the HUD's tool column. The web view can reload at any time and
/// lose the script. RootReload hears that, and the script goes back at once. Until the page answers that the script is
/// ready, Exiled's Toolkit checks for it every couple of seconds and this puts it back when the page says it is
/// missing (see <see cref="ScriptWatch"/>). Call <see cref="Update"/> once a frame. What the player pressed comes out of
/// <see cref="Command"/>, once the panel's own part of it (opening, closing, the keyboard, the + Add lists) is done here.
/// </summary>
internal sealed class CompanionPage
{
    private const string ScriptResource = "Companionship.page.js";
    private const string Global = "window.__slcompanionship";

    // Over the world the game keeps a click unless one of its own pages reported a button there, so while the panel
    // or the click menu is up every click is sent to the web UI under this name, and the game's hotkeys wait.
    private const string Window = "Companionship.window";

    private readonly WebPage _page;
    private readonly PageMailbox _messages = PageInbox.Listen(PageCommand.Prefix);
    private readonly WebKeyboard _keyboard = new();
    private readonly Action<string> _log;
    private readonly ScriptWatch _watch;
    private readonly Func<bool> _isHotkeyDown;
    private static readonly Func<bool> IsTypingAnywhere = () => Typing.IsActive;

    private KeyCode _hotkey = KeyCode.None;
    private bool _isLive;
    private bool _isButtonShown = true;
    private bool _isBadgeShown = true;
    private int _badge;
    private string _shownView = "";
    private readonly PanelJsonParts _jsonParts = new();

    public CompanionPage(Action<string> log, bool canHearReloads)
    {
        _log = log;
        _watch = new ScriptWatch { CanHearReloads = canHearReloads };
        _isHotkeyDown = () => Input.GetKeyDown(_hotkey);
        _page = new WebPage(typeof(CompanionPage).Assembly, ScriptResource, Global, PageCommand.Prefix + "noscript", log)
        {
            Words = PanelTexts.Words.Script,
            ToolkitScripts = new[] { WebPage.Text, WebPage.Look },
        };
    }

    /// <summary>A press from the panel or the click menu, after the panel has done its own part.</summary>
    public event Action<PageCommand>? Command;

    public bool IsOpen { get; private set; }

    public bool IsMenuOpen { get; private set; }

    /// <summary>The tab the panel is on, or opens on next.</summary>
    public string Tab { get; private set; } = "today";

    public void Install() => _page.Install();

    /// <summary>
    /// The page's messages, the hotkey and Esc. Main thread, once a frame. The messages wait in a queue the web view's
    /// thread fills, and keys have no event in Unity, so both are looked at here. Each is one cheap check while
    /// nothing happens.
    /// </summary>
    public void Update(double now)
    {
        KeepInstalled(now);
        TakeMessages();

        // A key typed into one of the panel's text boxes is text and not the hotkey. With no key down, there is nothing to check.
        if (_keyboard.IsClaimed || !Input.anyKeyDown) return;

        if (Hotkey.Fires(_hotkey != KeyCode.None, _isHotkeyDown, IsTypingAnywhere))
        {
            Toggle();

            return;
        }

        if ((IsOpen || IsMenuOpen) && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    /// <summary>Opens the panel on a tab ("today" when null), or switches to it. Away from home there is nothing to show.</summary>
    public void Open(string? tab = null)
    {
        if (!_isLive) return;

        if (tab != null && PageCommand.Tabs.Contains(tab)) Tab = tab;

        Shown(isOpen: true, isMenuOpen: false);
        _page.Call($"open({JsText.Literal(Tab)})");
    }

    /// <summary>The panel's view. Sent only when it differs from the last one sent, open or not, so the click menu has it too.</summary>
    public void Show(PanelView view)
    {
        var json = PanelJson.Write(view, _jsonParts);

        if (json == _shownView) return;

        if (_page.Call($"show({json})")) _shownView = json;
    }

    /// <summary>Sends the next view even when it is the same as the last one. The page shows a changed setting before the plugin has kept it.</summary>
    public void ForgetView() => _shownView = "";

    /// <summary>The click menu at the mouse, with the rows there is something to do for. Shuts the panel. Send a view first.</summary>
    public void OpenMenu(ClickMenuView menu)
    {
        var mouse = Input.mousePosition;
        var x = Screen.width > 0 ? mouse.x / Screen.width : 0.5f;
        // Unity counts from the bottom of the screen, the page from the top.
        var y = Screen.height > 0 ? 1f - mouse.y / Screen.height : 0.5f;

        Shown(isOpen: false, isMenuOpen: _page.Call($"menu({PanelJson.WriteMenu(menu)},{Number(x)},{Number(y)})"));
        _keyboard.Release();
    }

    /// <summary>Shuts the panel and the click menu, and gives the keyboard back.</summary>
    public void Close()
    {
        Shown(isOpen: false, isMenuOpen: false);
        _keyboard.Release();
        _page.Call("close()");
    }

    /// <summary>The count on the heart button: what needs the player.</summary>
    public void SetBadge(int count)
    {
        if (count == _badge) return;

        _badge = count;
        _page.Call($"badge({count})");
    }

    /// <summary>Whether a game where she lives is loaded. The heart button shows only then.</summary>
    public void SetLive(bool isLive)
    {
        if (isLive == _isLive) return;

        _isLive = isLive;

        // Away from home there is nothing to show, and an open panel would keep holding every click.
        if (!isLive && (IsOpen || IsMenuOpen)) Close();

        SendLive();
    }

    /// <summary>
    /// The Panel settings, applied live: the heart button, its count and the hotkey, a Unity KeyCode name ("None" or
    /// one that doesn't parse leaves it unbound).
    /// </summary>
    public void ApplyPanel(bool showButton, bool showBadge, string hotkey)
    {
        _isButtonShown = showButton;
        _isBadgeShown = showBadge;
        _hotkey = Enum.TryParse<KeyCode>(hotkey, ignoreCase: false, out var key) ? key : KeyCode.None;
        SendLive();
    }

    /// <summary>A + Add list, sent to the picker that asked for it.</summary>
    public void SendItems(ItemPicker picker)
    {
        var list = PanelJson.WriteItems(ItemCatalog.For(picker));

        _page.Call($"items({JsText.Literal(PageCommand.WordOf(picker))},{list})");
    }

    /// <summary>Puts the script back after a reload, and probes for it only while the page has not answered yet.</summary>
    private void KeepInstalled(double now)
    {
        if (RootReload.TakeReload())
        {
            _watch.Reloaded();
            _page.Install();
        }

        if (_watch.ShouldProbe) _page.KeepInstalled(now);
    }

    private void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    private void SendLive()
    {
        var keyName = _hotkey == KeyCode.None ? "" : _hotkey.ToString();

        _page.Call($"live({Bool(_isLive)},{Bool(_isButtonShown)},{Bool(_isBadgeShown)},{JsText.Literal(keyName)})");
    }

    /// <summary>The page's messages since the last frame, in the order sent; one the plugin can't read does nothing.</summary>
    private void TakeMessages()
    {
        while (_messages.TryTake(out var message))
        {
            if (PageCommand.Parse(message) is not { } command)
            {
                // It may have been a setting with a value she can't use, which the page is showing now.
                ForgetView();

                continue;
            }

            try
            {
                Handle(command);
                Command?.Invoke(command);
            }
            catch (Exception ex)
            {
                _log($"page command {command} failed: {ex}");
            }
        }
    }

    private void Handle(PageCommand command)
    {
        switch (command)
        {
            case PageCommand.Toggle:
                Toggle();
                break;
            case PageCommand.Close:
                Close();
                break;
            case PageCommand.Open open:
                // The panel switches tabs itself; Open Companionship in the click menu needs the panel opened.
                if (IsOpen) Tab = open.Tab;
                else Open(open.Tab);
                break;
            case PageCommand.Ready:
                _log("page script ready");
                _watch.Answered();
                _page.ForgetWords();
                ForgetView();
                // A reloaded page has no text box and no click menu, so nothing may keep holding the keys and the clicks for them.
                _keyboard.Release();
                Shown(IsOpen, isMenuOpen: false);
                SendLive();
                _page.Call($"badge({_badge})");
                if (IsOpen) Open();
                break;
            case PageCommand.NoScript:
                _page.Install();
                break;
            case PageCommand.Note note:
                _log("page: " + note.Text);
                break;
            case PageCommand.Focus focus:
                if (focus.IsTyping) _keyboard.Claim();
                else _keyboard.Release();
                break;
            case PageCommand.Items items:
                SendItems(items.Picker);
                break;
            case PageCommand.Cook or PageCommand.Ask or PageCommand.Pause or PageCommand.Resume:
                // The page shut the click menu before it sent these.
                Shown(IsOpen, isMenuOpen: false);
                break;
        }
    }

    /// <summary>Notes what is up, and holds the clicks and hotkeys while either one is, letting go once neither is.</summary>
    private void Shown(bool isOpen, bool isMenuOpen)
    {
        var wasUp = IsOpen || IsMenuOpen;

        IsOpen = isOpen;
        IsMenuOpen = isMenuOpen;

        if (IsOpen || IsMenuOpen) InputGate.Opened(Window);
        else if (wasUp) InputGate.Closed(Window);
    }

    private static string Bool(bool value) => value ? "true" : "false";

    private static string Number(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);
}
