using Silk.NET.Input;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2MenuScene
{
    Ds2MenuAction _pendingAction;

    public Ds2FrontendScreen ActiveScreen => _frontend?.Screen ?? Ds2FrontendScreen.MainMenu;
    bool OnFrontend => _frontend is not null && _frontend.Screen != Ds2FrontendScreen.MainMenu;
    bool OptionsOpen => _frontend is { Screen: Ds2FrontendScreen.Options }
        && _optionsPanel is { IsOpen: true } && _ds2Options is not null && _panelRenderer is not null;

    public Ds2MenuAction ConsumeAction()
    {
        var a = _pendingAction;
        _pendingAction = Ds2MenuAction.None;
        return a;
    }

    public void Tick(float dt)
    {
        if (_frontend is null)
        {
            _controller.Tick(dt);
            var legacy = _controller.ConsumeAction();
            if (legacy != Ds2MenuAction.None) _pendingAction = legacy;
            return;
        }
        if (_frontend.Screen == Ds2FrontendScreen.MainMenu)
        {
            _controller.Tick(dt);
            switch (_controller.ConsumeAction())
            {
                case Ds2MenuAction.SinglePlayer: _frontend.OpenSinglePlayer(); break;
                case Ds2MenuAction.About: _frontend.OpenAbout(); break;
                case Ds2MenuAction.Options:
                    OpenOptionsScreen();
                    break;
                case Ds2MenuAction.Multiplayer: _frontend.OpenMultiplayer(); break;
                case Ds2MenuAction.Exit: _pendingAction = Ds2MenuAction.Exit; break;
            }
            return;
        }
        if (_frontend.Screen == Ds2FrontendScreen.Options)
        {
            if (_optionsPanel is { IsOpen: false }) _frontend.OpenMainMenu();
            return;
        }
        if (_frontend.ConsumeAction() == Ds2FrontendAction.LaunchRegion)
            _pendingAction = Ds2MenuAction.LaunchRegion;
    }

    void OpenOptionsScreen()
    {
        if (_openOptions is not null) _openOptions();
        else
        {
            _optionsPanel?.Open();
            _ds2Options?.Reset();
        }
        _frontend?.OpenOptions();
    }

    void ApplyOptionAudio()
    {
        if (_ds2Options is not null && _ds2Options.ConsumeAudioChanged())
            _applyStagedAudio?.Invoke();
    }
}
