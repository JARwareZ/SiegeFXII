using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2FrontendFlow
{
    public Ds2PanelDocument? CurrentDocument => Screen switch
    {
        Ds2FrontendScreen.About => _about,
        Ds2FrontendScreen.SinglePlayer => _singlePlayer,
        Ds2FrontendScreen.CreateParty => _createParty,
        Ds2FrontendScreen.Difficulty => _difficulty,
        Ds2FrontendScreen.Multiplayer => _multiplayer,
        _ => null,
    };

    public Ds2PanelDocument? ModalDocument => _modal switch
    {
        Ds2FrontendModal.SelectName => _selectName,
        Ds2FrontendModal.Notice => _frontendDialog,
        _ => null,
    };

    public bool IsModalOpen => _modal != Ds2FrontendModal.None;

    void SetScreen(Ds2FrontendScreen screen)
    {
        Screen = screen;
        _modal = Ds2FrontendModal.None;
        HoverName = null;
        PressedName = null;
        Console.WriteLine($"[ds2-frontend] screen -> {screen.ToString().ToLowerInvariant()}");
    }

    public void OpenMainMenu() => SetScreen(Ds2FrontendScreen.MainMenu);
    public void OpenAbout() => SetScreen(Ds2FrontendScreen.About);
    public void OpenSinglePlayer() => SetScreen(Ds2FrontendScreen.SinglePlayer);
    public void OpenCreateParty() => SetScreen(Ds2FrontendScreen.CreateParty);
    public void OpenDifficulty() => SetScreen(Ds2FrontendScreen.Difficulty);
    public void OpenOptions() => SetScreen(Ds2FrontendScreen.Options);
    public void OpenMultiplayer() => SetScreen(Ds2FrontendScreen.Multiplayer);

    public void OpenModal(Ds2FrontendModal modal)
    {
        _modal = modal;
        HoverName = null;
        PressedName = null;
    }

    public void CloseModal()
    {
        _modal = Ds2FrontendModal.None;
        HoverName = null;
        PressedName = null;
    }

    public Ds2FrontendAction ConsumeAction()
    {
        var a = PendingAction;
        PendingAction = Ds2FrontendAction.None;
        return a;
    }

    public bool IsVisible(Ds2PanelWidget w)
    {
        if (Screen == Ds2FrontendScreen.CreateParty && w.Name == "button_back_main")
            return false;
        if (Screen == Ds2FrontendScreen.SinglePlayer && !HasSavedHeroes
            && w.Name is "text_class" or "text_hero_name" or "text_level" or "text_party_index"
                or "object_view_party")
            return false;
        return w.Visible;
    }

    public bool IsDisabled(Ds2PanelWidget w)
    {
        if (Screen == Ds2FrontendScreen.SinglePlayer && !HasSavedHeroes
            && w.Name is "button_delete" or "button_next" or "button_party_left"
                or "button_party_right" or "text_delete" or "text_next")
            return true;
        if (Screen == Ds2FrontendScreen.CreateParty
            && SelectedRace is { HasGender: false }
            && w.Name is "button_gender_back" or "button_gender_next")
            return true;
        return false;
    }

    public string? TextFor(Ds2PanelWidget w)
    {
        if (Screen == Ds2FrontendScreen.CreateParty)
        {
            switch (w.Name)
            {
                case "name_edit_box": return _heroName;
                case "text_race_name": return SelectedRace?.ScreenName;
                case "text_box_race_description": return SelectedRace?.Description;
            }
        }
        if (_modal == Ds2FrontendModal.Notice && w.Name == "dialog_text_box")
            return ModalText;
        return null;
    }

    public string? ActiveHelpText
    {
        get
        {
            if (HoverName is null || _modal != Ds2FrontendModal.None) return null;
            var doc = CurrentDocument;
            return doc?.Widgets.FirstOrDefault(w =>
                string.Equals(w.Name, HoverName, StringComparison.Ordinal))?.HelpText;
        }
    }
}
