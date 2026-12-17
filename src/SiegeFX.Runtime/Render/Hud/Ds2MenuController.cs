using Silk.NET.Input;
using SiegeFX.Core.Assets;
namespace SiegeFX.Runtime.Render.Hud;
/// <summary>Actions the host drains from the DS2 main menu each frame.</summary>
/// <summary>Main-menu actions drained by the DS2 menu scene: sub-screens
/// open real GAS views; Exit/LaunchRegion are host-level outcomes.</summary>
internal enum Ds2MenuAction
{
    None, SinglePlayer, Exit, About, Options, Multiplayer, LaunchRegion
}
/// <summary>
/// Input/state controller for the DS2 main menu: hit-testing against the
/// parsed GAS widget rects, hover/press state, keyboard navigation and the
/// mapping from GAS message actions to host operations or placeholder notices.
/// </summary>
internal sealed class Ds2MenuController
{
    private const string PartyContinueGroup = "party_continue";
    private readonly Ds2UiDocument _doc;
    private readonly List<Ds2UiWidget> _buttons;
    public Ds2MenuAction PendingAction { get; private set; }
    public string? HoveredName { get; private set; }
    public string? PressedName { get; private set; }
    public string? Notice { get; private set; }
    public float NoticeRemaining { get; private set; }
    public int ActionableCount => _buttons.Count;
    public Ds2MenuController(Ds2UiDocument doc)
    {
        _doc = doc;
        // Continue's group is hidden (no DS2 save support) and the 9px credits
        // hotspot is not a primary menu button, so neither enters navigation.
        _buttons = doc.Widgets
            .Where(w => w.Kind == Ds2UiWidgetKind.Button && w.Action is not null
                        && !IsHidden(w) && w.Rect.Width >= 20 && w.Rect.Height >= 20)
            .OrderBy(w => w.Rect.Y0).ThenBy(w => w.Rect.X0).ToList();
    }
    private static bool IsHidden(Ds2UiWidget w) =>
        string.Equals(w.Group, PartyContinueGroup, StringComparison.OrdinalIgnoreCase);
    public static bool IsVisible(Ds2UiWidget w) => !IsHidden(w);
    public string? ActiveName { get; private set; }
    public int SelectedIndex { get; private set; } = -1;
    private bool _keyboardFocus;
    private Ds2UiWidget? FindButton(string? name) =>
        name is null ? null : _buttons.FirstOrDefault(b => b.Name == name);
    public bool IsActive(string widgetName) =>
        string.Equals(ActiveName, widgetName, StringComparison.Ordinal);
    public bool IsPressed(string widgetName) =>
        string.Equals(PressedName, widgetName, StringComparison.Ordinal);
    public string? ActiveHelpText => FindButton(HoveredName)?.HelpText
        ?? (_keyboardFocus ? SelectedButton?.HelpText : null);
    private Ds2UiWidget? SelectedButton =>
        SelectedIndex >= 0 && SelectedIndex < _buttons.Count ? _buttons[SelectedIndex] : null;
    private string? MouseHitName(float px, float py, int viewportW, int viewportH)
    {
        var layout = Ds2UiLayout.ForMenu(viewportW, viewportH);
        // Topmost (last drawn) actionable button wins.
        for (int i = _buttons.Count - 1; i >= 0; i--)
            if (layout.Contains(_buttons[i], px, py)) return _buttons[i].Name;
        return null;
    }
    public void UpdateMouse(float px, float py, int viewportW, int viewportH)
    {
        var hit = MouseHitName(px, py, viewportW, viewportH);
        if (hit is not null)
        {
            HoveredName = hit;
            _keyboardFocus = false;
            SelectedIndex = _buttons.FindIndex(b => b.Name == hit);
        }
        else
        {
            HoveredName = null;
        }
        RefreshActive();
    }
    public void OnMouseDown(float px, float py, int viewportW, int viewportH)
    {
        PressedName = MouseHitName(px, py, viewportW, viewportH);
        RefreshActive();
    }
    public void OnMouseUp(float px, float py, int viewportW, int viewportH)
    {
        var hit = MouseHitName(px, py, viewportW, viewportH);
        var pressed = PressedName;
        PressedName = null;
        RefreshActive();
        if (hit is not null && string.Equals(hit, pressed, StringComparison.Ordinal))
            Activate(FindButton(hit)!);
    }
    public bool OnKey(Key key)
    {
        if (_buttons.Count == 0) return false;
        if (key == Key.Down || key == Key.Right || key == Key.Tab)
        {
            SelectedIndex = (SelectedIndex + 1) % _buttons.Count;
            _keyboardFocus = true; HoveredName = null; RefreshActive(); return true;
        }
        if (key == Key.Up || key == Key.Left)
        {
            SelectedIndex = SelectedIndex <= 0 ? _buttons.Count - 1 : SelectedIndex - 1;
            _keyboardFocus = true; HoveredName = null; RefreshActive(); return true;
        }
        if (key == Key.Enter || key == Key.KeypadEnter)
        {
            var b = SelectedButton ?? _buttons[0];
            if (b is not null) Activate(b);
            return true;
        }
        if (key == Key.Escape)
        {
            Console.WriteLine("[ds2-menu] Escape -> Exit");
            PendingAction = Ds2MenuAction.Exit;
            return true;
        }
        return false;
    }
    private void RefreshActive() => ActiveName = HoveredName
        ?? (_keyboardFocus ? SelectedButton?.Name : null);
    private void Activate(Ds2UiWidget widget)
    {
        var action = widget.Action ?? "";
        Console.WriteLine($"[ds2-menu] click '{widget.Name}' -> {action}");
        if (action.Equals("SelectSinglePlayer$", StringComparison.OrdinalIgnoreCase))
            PendingAction = Ds2MenuAction.SinglePlayer;
        else if (action.Equals("SelectExit$", StringComparison.OrdinalIgnoreCase))
            PendingAction = Ds2MenuAction.Exit;
        else if (action.Equals("SelectMultiplayer$", StringComparison.OrdinalIgnoreCase))
            PendingAction = Ds2MenuAction.Multiplayer;
        else if (action.Equals("SelectOptions$", StringComparison.OrdinalIgnoreCase))
            PendingAction = Ds2MenuAction.Options;
        else if (action.Equals("SelectAbout$", StringComparison.OrdinalIgnoreCase))
            PendingAction = Ds2MenuAction.About;
        else if (action.Equals("SelectContinue$", StringComparison.OrdinalIgnoreCase))
            ShowNotice("Continue is not available in this build.");
        else
            ShowNotice($"{widget.Name} is not available in this build.");
    }
    private void ShowNotice(string message)
    {
        Notice = message;
        NoticeRemaining = 3.5f;
        Console.WriteLine($"[ds2-menu] {message}");
    }
    public void Tick(float dt)
    {
        if (NoticeRemaining <= 0f) return;
        NoticeRemaining -= dt;
        if (NoticeRemaining <= 0f) { Notice = null; NoticeRemaining = 0f; }
    }
    public Ds2MenuAction ConsumeAction() { var a = PendingAction; PendingAction = Ds2MenuAction.None; return a; }
}
