using System.Text;
using SiegeFX.Core.Assets;
using SiegeFX.Runtime.Render.Hud;

namespace SiegeFX.Tests;

internal static class Ds2FrontendFlowFixtures
{
    internal const int Vw = 1280, Vh = 720;

    internal static string Btn(string name, float x0, float y0, float x1, float y1, string action = "A$") => $$"""
        [t:button,n:{{name}}]
        {
            rect = {{x0}},{{y0}},{{x1}},{{y1}};
            [messages] { onbuttonpress = call({{action}}); }
        }
        """;

    internal static string Doc(string header, params string[] widgets) =>
        header + "\n{\n" + string.Join("\n", widgets) + "\n}\n";

    internal const string Races = """
        [race_descriptions]
        {
            [human] { gender = true; screen_name = "Human"; description = "Humans."; }
            [elf] { gender = true; screen_name = "Elf"; description = "Elves."; }
            [half_giant] { gender = false; screen_name = "Half-Giant"; description = "Giants."; }
            [dryad] { gender = false; screen_name = "Dryad"; description = "Dryads."; }
        }
        """;

    internal static Dictionary<string, string> Fixtures(params (string Path, string Gas)[] extras)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [Ds2FrontendFlow.AboutPath] = Doc("[about_dialog]",
                Btn("button_close", 347, 417, 449, 433, "close_about")),
            [Ds2FrontendFlow.SinglePlayerPath] = Doc("[t:interface,n:single_player]",
                Btn("button_back", 13, 536, 176, 600),
                Btn("button_create_new", 294, 465, 504, 514),
                Btn("button_delete", 294, 509, 507, 554),
                Btn("button_next", 625, 536, 787, 600),
                Btn("button_party_left", 241, 424, 273, 456),
                Btn("button_party_right", 523, 424, 555, 456),
                "[t:text,n:text_hero_name] { rect = 301,395,500,415; text = \"Hero Name Goes Here\"; }"),
            [Ds2FrontendFlow.CreatePartyPath] = Doc("[t:interface,n:create_party]",
                Btn("button_back", 13, 536, 176, 600),
                Btn("button_back_main", 13, 536, 176, 600),
                Btn("button_next", 625, 536, 787, 600),
                Btn("button_race_back", 51, 170, 83, 202),
                Btn("button_race_next", 208, 169, 240, 201),
                Btn("button_gender_back", 553, 170, 585, 202),
                Btn("button_gender_next", 709, 170, 741, 202),
                "[t:edit_box,n:name_edit_box] { rect = 286,518,510,534; }",
                "[t:text,n:text_race_name] { rect = 78,215,218,236; text = \"Race Name\"; }",
                "[t:text_box,n:text_box_race_description] { rect = 64,240,228,403; text = \"Race description\"; }"),
            [Ds2FrontendFlow.DifficultyPath] = Doc("[t:interface,n:difficulty_menu]",
                Btn("button_back", 13, 538, 176, 600),
                Btn("button_easy", 296, 211, 504, 257),
                Btn("button_normal", 294, 257, 504, 304),
                Btn("button_hard", 295, 306, 505, 353)),
            [Ds2FrontendFlow.MultiplayerProviderPath] = Doc("[t:interface,n:multiplayer_provider]",
                Btn("button_back", 13, 536, 176, 600),
                Btn("button_network", 295, 257, 503, 303),
                Btn("button_internet", 295, 304, 503, 352),
                Btn("button_gamespy", 295, 353, 503, 399)),
            [Ds2FrontendFlow.SelectNamePath] = Doc("[select_name_dialog]",
                Btn("button_select_name_okay", 350, 334, 450, 350, "exit_select_name")),
            [Ds2FrontendFlow.FrontendDialogPath] = Doc("[frontend_dialog]",
                Btn("dialog_button_center", 280, 274, 360, 290, "dialog_center"),
                "[t:text_box,n:dialog_text_box] { rect = 208,191,432,262; }"),
            [Ds2FrontendFlow.RaceDescriptionsPath] = Races,
        };
        foreach (var (path, gas) in extras) map[path] = gas;
        return map;
    }

    internal static Ds2FrontendFlow NewFlow(Dictionary<string, string>? map = null, bool saves = false)
    {
        map ??= Fixtures();
        var lib = Ds2PanelLibrary.FromSources(Array.Empty<string>());
        byte[]? Load(string path) => map.TryGetValue(path, out var gas) ? Encoding.UTF8.GetBytes(gas) : null;
        return new Ds2FrontendFlow(lib, Load, saves);
    }

    internal static (float X, float Y) Center(Ds2PanelDocument doc, string name)
    {
        var w = doc.Find(name)!;
        var r = Ds2PanelRenderer.Transform(doc, Vw, Vh).Map(w.Rect);
        return (r.X0 + r.Width * 0.5f, r.Y0 + r.Height * 0.5f);
    }

    internal static void Click(Ds2FrontendFlow flow, Ds2PanelDocument doc, string name)
    {
        var (x, y) = Center(doc, name);
        flow.OnMouseMove(Vw, Vh, x, y);
        flow.OnMouseDown(Vw, Vh, x, y);
        flow.OnMouseUp(Vw, Vh, x, y);
    }
}
