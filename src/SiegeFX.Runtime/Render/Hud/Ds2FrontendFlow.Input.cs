using Silk.NET.Input;
using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2FrontendFlow
{
    const string ExcludedNameChars = "<>:\\|?*.%;";

    Ds2PanelWidget? Hit(int vw, int vh, float px, float py)
    {
        if (Screen is Ds2FrontendScreen.MainMenu or Ds2FrontendScreen.Options) return null;
        var doc = IsModalOpen ? ModalDocument : CurrentDocument;
        if (doc is null) return null;
        return Ds2PanelRenderer.HitDocument(doc, vw, vh, px, py,
            w => w.IsActionable && IsVisible(w) && !IsDisabled(w));
    }

    public void OnMouseMove(int vw, int vh, float px, float py) =>
        HoverName = Hit(vw, vh, px, py)?.Name;

    public void OnMouseDown(int vw, int vh, float px, float py) =>
        PressedName = Hit(vw, vh, px, py)?.Name;

    public void OnMouseUp(int vw, int vh, float px, float py)
    {
        var hit = Hit(vw, vh, px, py);
        var pressed = PressedName;
        PressedName = null;
        if (hit is null || !string.Equals(hit.Name, pressed, StringComparison.Ordinal)) return;
        Activate(hit);
    }

    void Activate(Ds2PanelWidget widget)
    {
        Console.WriteLine($"[ds2-frontend] click '{widget.Name}' on {Screen.ToString().ToLowerInvariant()}");
        if (IsModalOpen)
        {
            if (widget.Name is "button_select_name_okay" or "dialog_button_center"
                or "dialog_button_left" or "dialog_button_right")
                CloseModal();
            return;
        }
        switch (Screen)
        {
            case Ds2FrontendScreen.About:
                if (widget.Name == "button_close") OpenMainMenu();
                break;
            case Ds2FrontendScreen.SinglePlayer:
                if (widget.Name == "button_back") OpenMainMenu();
                else if (widget.Name == "button_create_new") OpenCreateParty();
                break;
            case Ds2FrontendScreen.CreateParty:
                if (widget.Name is "button_back" or "button_back_main") OpenSinglePlayer();
                else if (widget.Name == "button_next") ConfirmCreateParty();
                else if (widget.Name == "button_race_back") CycleRace(-1);
                else if (widget.Name == "button_race_next") CycleRace(1);
                else if (widget.Name is "button_gender_back" or "button_gender_next")
                    CycleGender();
                break;
            case Ds2FrontendScreen.Difficulty:
                if (widget.Name == "button_back") OpenCreateParty();
                else if (widget.Name == "button_easy") ChooseDifficulty(GameDifficulty.Easy);
                else if (widget.Name == "button_normal") ChooseDifficulty(GameDifficulty.Normal);
                else if (widget.Name == "button_hard") ChooseDifficulty(GameDifficulty.Hard);
                break;
            case Ds2FrontendScreen.Multiplayer:
                if (widget.Name == "button_back") OpenMainMenu();
                else if (widget.Name is "button_network" or "button_internet" or "button_gamespy")
                    OpenModal(Ds2FrontendModal.Notice);
                break;
        }
    }

    void ConfirmCreateParty()
    {
        if (string.IsNullOrWhiteSpace(_heroName)) OpenModal(Ds2FrontendModal.SelectName);
        else OpenDifficulty();
    }

    void CycleRace(int delta)
    {
        if (_races.Count == 0) return;
        _raceIndex = ((_raceIndex + delta) % _races.Count + _races.Count) % _races.Count;
        if (SelectedRace is { HasGender: false }) _female = false;
    }

    void CycleGender()
    {
        if (SelectedRace is { HasGender: true }) _female = !_female;
    }

    void ChooseDifficulty(GameDifficulty difficulty)
    {
        SelectedDifficulty = difficulty;
        PendingAction = Ds2FrontendAction.LaunchRegion;
        Console.WriteLine($"[ds2-frontend] difficulty -> {difficulty}");
    }

    public bool OnKey(Key key)
    {
        if (Screen is Ds2FrontendScreen.MainMenu or Ds2FrontendScreen.Options) return false;
        if (key == Key.Escape)
        {
            if (IsModalOpen) CloseModal();
            else if (Screen == Ds2FrontendScreen.About) OpenMainMenu();
            else if (Screen == Ds2FrontendScreen.SinglePlayer) OpenMainMenu();
            else if (Screen == Ds2FrontendScreen.CreateParty) OpenSinglePlayer();
            else if (Screen == Ds2FrontendScreen.Difficulty) OpenCreateParty();
            else if (Screen == Ds2FrontendScreen.Multiplayer) OpenMainMenu();
            return true;
        }
        if (key is Key.Enter or Key.KeypadEnter)
        {
            if (IsModalOpen) { CloseModal(); return true; }
            if (Screen == Ds2FrontendScreen.CreateParty) { ConfirmCreateParty(); return true; }
            return false;
        }
        if (key == Key.Backspace && Screen == Ds2FrontendScreen.CreateParty && !IsModalOpen)
        {
            if (_heroName.Length > 0) _heroName = _heroName[..^1];
            return true;
        }
        return false;
    }

    public void OnChar(char c)
    {
        if (Screen != Ds2FrontendScreen.CreateParty || IsModalOpen) return;
        if (c == '\b')
        {
            if (_heroName.Length > 0) _heroName = _heroName[..^1];
            return;
        }
        if (c < ' ' || ExcludedNameChars.Contains(c)) return;
        if (_heroName.Length < MaxHeroNameLength) _heroName += c;
    }
}
