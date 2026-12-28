using Companionship.Core;
using ExiledToolkit.Web;
using Jint;

namespace Companionship.Tests;

/// <summary>
/// page.js exactly as the plugin embeds it, run in Jint with Exiled's Toolkit's page API (api.js, from the Toolkit's
/// source) on top of FakePage.js (Root.html, the game's HUD page and the vuplex bridge). The calls into the script are
/// the ones CompanionPage makes, with the words PageWords hands it first, and what the script posts is parsed with the
/// real PageCommand, so a test sees the commands the plugin would act on.
/// </summary>
internal sealed class PageScript
{
    private readonly Engine _engine = new();

    /// <param name="isToolkitFirst">
    /// The game runs the Toolkit's script first, or with false Companionship's first; then the Toolkit's runs only at
    /// <see cref="LoadToolkit"/>.
    /// </param>
    public PageScript(bool isToolkitFirst = true, bool isChinese = false)
    {
        _engine.Execute(Resource("Companionship.Tests.FakePage.js"));

        if (isToolkitFirst) _engine.Execute(Resource("ExiledToolkit.api.js"));

        // The plugin sends the Toolkit's text.js and look.js just ahead of the words and page.js, so they are there whichever loads first.
        _engine.Execute(Resource("ExiledToolkit.text.js"));
        _engine.Execute(Resource("ExiledToolkit.look.js"));
        _engine.Execute(PanelTexts.Words.Script(isChinese));
        _engine.Execute(Resource("Companionship.page.js"));
        Hear();
    }

    /// <summary>Every command the script sent the plugin, its ready message and diag notes aside.</summary>
    public List<PageCommand> Sent { get; } = new();

    public bool HasSaidReady { get; private set; }

    public void LoadToolkit() => Run(Resource("ExiledToolkit.api.js"));

    public void Run(string statements)
    {
        _engine.Execute(statements);
        Hear();
    }

    public string Text(string expression) => _engine.Evaluate($"String({expression})").AsString();

    public bool Is(string expression) => _engine.Evaluate($"!!({expression})").AsBoolean();

    public int Count(string expression) => (int)_engine.Evaluate($"Number({expression})").AsNumber();

    /// <summary>One run of the Toolkit's 250 ms page check, which hands the HUD page to the script.</summary>
    public void Poll() => Run("poll()");

    public void OpenHud() => Run("openHud()");

    public void Click(string expression) => Run($"click({expression})");

    /// <summary>Clicks the first button for an action and its arguments; fails when the window has none.</summary>
    public void Press(string action, string? args = null)
    {
        var button = args == null ? $"panelButton({JsText.Literal(action)})" : $"panelButton({JsText.Literal(action)},{JsText.Literal(args)})";

        if (!Is(button)) throw new InvalidOperationException($"no button for {action} {args}");

        Click(button);
    }

    public bool HasButton(string action, string? args = null) =>
        Is(args == null ? $"panelButton({JsText.Literal(action)})" : $"panelButton({JsText.Literal(action)},{JsText.Literal(args)})");

    public void Show(PanelView view) => Call($"show({PanelJson.Write(view)})");

    public void Open(string tab) => Call($"open({JsText.Literal(tab)})");

    public void Close() => Call("close()");

    public void Menu(ClickMenuView menu) => Call($"menu({PanelJson.WriteMenu(menu)},0.4,0.3)");

    public void Live(bool isLive, bool showButton = true, bool showBadge = true, string key = "") =>
        Call($"live({Bool(isLive)},{Bool(showButton)},{Bool(showBadge)},{JsText.Literal(key)})");

    public void Badge(int count) => Call($"badge({count})");

    public void Items(string picker, IReadOnlyList<PickItem> items) => Call($"items({JsText.Literal(picker)},{PanelJson.WriteItems(items)})");

    private void Call(string expression) => Run("window.__slcompanionship." + expression);

    private static string Bool(bool value) => value ? "true" : "false";

    /// <summary>Takes what the script posted since the last look.</summary>
    private void Hear()
    {
        var count = (int)_engine.Evaluate("posted.length").AsNumber();
        var messages = Enumerable.Range(0, count).Select(i => _engine.Evaluate($"posted[{i}]").AsString()).ToList();

        _engine.Execute("posted.length = 0");

        foreach (var message in messages)
        {
            var command = PageCommand.Parse(message) ?? throw new InvalidOperationException("the page sent a message the plugin cannot read: " + message);

            if (command is PageCommand.Ready) HasSaidReady = true;
            else if (command is not PageCommand.Note) Sent.Add(command);
        }
    }

    private static string Resource(string name)
    {
        using var stream = typeof(PageScript).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException(name + " is not embedded in the test assembly");
        using var reader = new StreamReader(stream);

        return reader.ReadToEnd();
    }
}
