using SiegeFX.Core.Assets;

namespace SiegeFX.Runtime.Render.Hud;

internal enum Ds2CharacterHitKind { None, Widget, PaperdollSlot, InventoryItem, SpellSlot }

internal readonly record struct Ds2CharacterHit(
    Ds2CharacterHitKind Kind, string Widget = "", string? Action = null,
    string? Slot = null, int Index = -1);

/// <summary>Authentic DS2 character window: header tabs + level bar, the
/// Inventory tab (header bar, paperdoll/stats from character_main_tab.gas,
/// 5x13 bag from character_inventory.gas + character_grids.gas), the
/// Specialties tab (character_skills_tab.gas) and the Spell Book tab
/// (character_spellbook_tab.gas). Host supplies runtime state/icons; game
/// rules stay in RenderHost.</summary>
internal sealed partial class Ds2CharacterScreen
{
    public const string HeaderTabsPath =
        "/ui/interfaces/backend/character_header_tabs/character_header_tabs.gas";
    public const string HeaderBarPath =
        "/ui/interfaces/backend/character_header_bar/character_header_bar.gas";
    public const string MainTabPath =
        "/ui/interfaces/backend/character_main_tab/character_main_tab.gas";
    public const string InventoryPath =
        "/ui/interfaces/backend/character_inventory/character_inventory.gas";
    public const string SkillsTabPath =
        "/ui/interfaces/backend/character_skills_tab/character_skills_tab.gas";
    public const string SpellBookTabPath =
        "/ui/interfaces/backend/character_spellbook_tab/character_spellbook_tab.gas";
    public const string GridsPath =
        "/ui/interfaces/backend/character_grids/character_grids.gas";
    public const string PaperdollPositionsPath =
        "/ui/config/paperdoll_positions/paperdoll_positions.gas";

    readonly Ds2PanelDocument _tabs, _bar, _main, _invBg, _skills, _spellbook;
    readonly Ds2GasMeta _mainMeta;
    public Ds2PaperdollPanel Paperdoll { get; }
    public Ds2InventoryPanel Inventory { get; }
    public Ds2SpellBookPanel SpellBook { get; }
    public Ds2InventoryParty Party { get; }
    public Ds2PaperdollPositions PaperdollPositions { get; }
    public Ds2CharacterTab Tab { get; private set; } = Ds2CharacterTab.Inventory;
    public string? HoverName { get; private set; }
    public string? PressedName { get; private set; }
    public string? HoverSlot { get; private set; }
    public int HoverInventoryItem { get; private set; } = -1;
    public int HoverSpellSlot { get; private set; } = -1;
    Ds2CharacterHit _pressed;

    public int HeaderTabWidgets => _tabs.Widgets.Count;
    public int HeaderBarWidgets => _bar.Widgets.Count;
    public int MainTabWidgets => _main.Widgets.Count;
    public int InventoryWidgets => _invBg.Widgets.Count;
    public int SkillsWidgets => _skills.Widgets.Count;
    public int SpellBookWidgets => _spellbook.Widgets.Count;
    public int TotalWidgets => HeaderTabWidgets + HeaderBarWidgets + MainTabWidgets
        + InventoryWidgets + SkillsWidgets + SpellBookWidgets;
    public IEnumerable<Ds2PanelDocument> Documents
    {
        get
        {
            yield return _tabs; yield return _bar; yield return _main;
            yield return _invBg; yield return _skills; yield return _spellbook;
        }
    }

    public Ds2CharacterScreen(Ds2PanelRenderer renderer, Func<string, byte[]?>? pathLoader)
        : this(renderer.Library, path => DecodeGas(pathLoader, path)) { }

    public Ds2CharacterScreen(Ds2PanelLibrary library, Func<string, string?> gasLoader)
    {
        string? Load(string path) => gasLoader(path);
        string tabsGas = Load(HeaderTabsPath) ?? "";
        string barGas = Load(HeaderBarPath) ?? "";
        string mainGas = Load(MainTabPath) ?? "";
        string invGas = Load(InventoryPath) ?? "";
        string skillsGas = Load(SkillsTabPath) ?? "";
        string spellGas = Load(SpellBookTabPath) ?? "";
        _tabs = LoadDoc(library, tabsGas, HeaderTabsPath);
        _bar = LoadDoc(library, barGas, HeaderBarPath);
        _main = LoadDoc(library, mainGas, MainTabPath);
        _invBg = LoadDoc(library, invGas, InventoryPath);
        _skills = LoadDoc(library, skillsGas, SkillsTabPath);
        _spellbook = LoadDoc(library, spellGas, SpellBookTabPath);
        _mainMeta = Ds2GasMeta.Parse(mainGas);
        var barMeta = Ds2GasMeta.Parse(barGas);
        var gridSpec = Ds2InventoryGridSpec.Parse(Load(GridsPath));
        PaperdollPositions = Ds2PaperdollPositions.Parse(Load(PaperdollPositionsPath));
        Paperdoll = new Ds2PaperdollPanel(_main, _bar, _mainMeta, barMeta);
        Inventory = new Ds2InventoryPanel(_invBg, gridSpec);
        SpellBook = new Ds2SpellBookPanel(_spellbook);
        Party = new Ds2InventoryParty(library, gasLoader);
    }

    static string? DecodeGas(Func<string, byte[]?>? loader, string path)
    {
        try
        {
            var bytes = loader?.Invoke(path);
            return bytes is { Length: > 0 } ? GasDocument.DecodeText(bytes) : null;
        }
        catch { return null; }
    }

    static Ds2PanelDocument LoadDoc(Ds2PanelLibrary library, string gas, string sourceName)
    {
        if (string.IsNullOrWhiteSpace(gas)) return new Ds2PanelDocument { Name = sourceName };
        try { return library.LoadText(gas, sourceName); }
        catch { return new Ds2PanelDocument { Name = sourceName }; }
    }

    public void SetTab(Ds2CharacterTab tab)
    {
        Tab = tab;
        HoverName = PressedName = null;
        HoverSlot = null;
        HoverInventoryItem = -1;
        HoverSpellSlot = -1;
    }

    public static Ds2UiTransform Transform(int viewportW, int viewportH) =>
        Ds2UiTransform.Fit(viewportW, viewportH);
}
