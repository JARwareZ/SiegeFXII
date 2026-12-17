using Silk.NET.Input;

namespace SiegeFX.Runtime.Render.Hud;

internal sealed partial class Ds2MenuScene
{
    public void OnMouseMove(float px, float py, int vw, int vh)
    {
        if (OptionsOpen)
        {
            _ds2Options!.OnMouseMove(_panelRenderer!, vw, vh, px, py, _optionsPanel!);
            ApplyOptionAudio();
            return;
        }
        if (OnFrontend)
        {
            _frontend!.OnMouseMove(vw, vh, px, py);
            return;
        }
        _controller.UpdateMouse(px, py, vw, vh);
    }

    public void OnMouseDown(float px, float py, int vw, int vh)
    {
        if (OptionsOpen)
        {
            _ds2Options!.OnMouseDown(_panelRenderer!, vw, vh, px, py, _optionsPanel!);
            ApplyOptionAudio();
            return;
        }
        if (OnFrontend)
        {
            _frontend!.OnMouseDown(vw, vh, px, py);
            return;
        }
        _controller.OnMouseDown(px, py, vw, vh);
    }

    public void OnMouseUp(float px, float py, int vw, int vh)
    {
        if (OptionsOpen)
        {
            _ds2Options!.OnMouseUp(_panelRenderer!, vw, vh, px, py, _optionsPanel!);
            ApplyOptionAudio();
            if (_optionsPanel is { IsOpen: false }) _frontend?.OpenMainMenu();
            return;
        }
        if (OnFrontend)
        {
            _frontend!.OnMouseUp(vw, vh, px, py);
            return;
        }
        _controller.OnMouseUp(px, py, vw, vh);
    }

    public void OnRightClick(float px, float py, int vw, int vh)
    {
        if (!OptionsOpen) return;
        _ds2Options!.OnRightClick(_panelRenderer!, vw, vh, px, py, _optionsPanel!);
        ApplyOptionAudio();
    }

    public bool OnKey(Key key)
    {
        if (_frontend is null) return _controller.OnKey(key);
        switch (_frontend.Screen)
        {
            case Ds2FrontendScreen.MainMenu:
                return _controller.OnKey(key);
            case Ds2FrontendScreen.Options:
                if (key == Key.Escape && _optionsPanel is not null && _ds2Options is not null)
                {
                    if (!_ds2Options.HandleEscape(_optionsPanel)) _optionsPanel.OnEscape();
                    if (!_optionsPanel.IsOpen) _frontend.OpenMainMenu();
                }
                return true;
            default:
                _frontend.OnKey(key);
                return true;
        }
    }

    public void OnChar(char c)
    {
        if (_frontend is null || _frontend.Screen is Ds2FrontendScreen.MainMenu
            or Ds2FrontendScreen.Options) return;
        _frontend.OnChar(c);
    }

    public void OnScroll(float dy)
    {
        if (!OptionsOpen || _ds2Options is null || _optionsPanel is null) return;
        _ds2Options.OnScroll(dy, _optionsPanel);
    }

    public bool OpenDebugScreen(string name)
    {
        if (_frontend is null) return false;
        switch (name.Trim().ToLowerInvariant())
        {
            case "about": _frontend.OpenAbout(); return true;
            case "single_player": case "single": _frontend.OpenSinglePlayer(); return true;
            case "create_party": _frontend.OpenCreateParty(); return true;
            case "difficulty": _frontend.OpenDifficulty(); return true;
            case "multiplayer": _frontend.OpenMultiplayer(); return true;
            case "options": OpenOptionsScreen(); return true;
            default: return false;
        }
    }
}
