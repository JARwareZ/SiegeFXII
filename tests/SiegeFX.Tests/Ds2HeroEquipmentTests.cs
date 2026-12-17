using SiegeFX.Core.Assets;
using SiegeFX.Core.Tank;

namespace SiegeFX.Tests;

public class Ds2HeroEquipmentTests
{
    const string Gas = """
        [t:template,n:hero_human_male]
        {
            [aspect] { model = m_c_gah_amr_suit_ma_a1;
                [textures] { 0 = b_c_gah_hm_skin_01_01_npc; 1 = b_c_gah_amr_suit_ma_a1_011_01; } }
            [body] { armor_version = gah_amr; armor_race = ma; helmet_race = hm; }
            [inventory] { [equipment] { es_chest = amr_bdy_merc; es_feet = amr_bot_merc;
                es_head = amr_hlm_merc; es_forearms = amr_glv_merc; } }
        }
        [t:template,n:hero_elf_male]
        {
            specializes = hero_human_male;
            [body] { helmet_race = em; }
            [aspect] { model = m_c_gah_amr_suit_ma_a1;
                [textures] { 0 = b_c_gah_em_skin_01_11_npc; 1 = b_c_gah_amr_suit_ma_a1_011_11; } }
        }
        [t:template,n:amr_bdy_merc] { [defend] { armor_style = 002; armor_type = a4; } }
        [t:template,n:amr_bot_merc] { [defend] { armor_style = 002; armor_type = type04; } }
        [t:template,n:amr_hlm_merc] { [defend] { armor_style = 03; armor_type = type19; } }
        [t:template,n:amr_glv_merc] { [defend] { armor_style = 002; armor_type = type02; } }
        [t:template,n:guard]
        {
            specializes = hero_human_male;
            [aspect] { model = m_c_gah_amr_suit_ma_a4; }
        }
        [t:template,n:ds1_farmboy]
        {
            [aspect] { model = m_c_gah_fb_pos_a1; }
            [body] { armor_version = gah_fb; }
        }
        """;

    static (TemplateStore Store, AssetResolver Resolver, string Tmp, TankFile Tank) Load()
    {
        var store = new TemplateStore();
        store.RegisterFromGasText(Gas);
        var writer = new TankWriter { Title = "ds2 armor test" };
        writer.Add("/world/global/armor_lookup.gas",
            "[armor_subtype_lookup] { a1 = a, a; a4 = a, a; }"u8.ToArray());
        var tmp = Path.Combine(Path.GetTempPath(), $"siegefx-ds2arm-{Guid.NewGuid():N}.ds2res");
        writer.Write(tmp, new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var tank = TankFile.Open(tmp);
        var resolver = new AssetResolver();
        resolver.Add(new TankReader(tank), "Logic.ds2res");
        return (store, resolver, tmp, tank);
    }

    [Fact]
    public void Ds2HeroResolvesDs2ArmorNames()
    {
        var (store, resolver, tmp, tank) = Load();
        try
        {
            Assert.True(store.TryGet("hero_human_male", out var hero));
            Assert.True(EquipmentResolver.IsDs2ArmorTemplate(store, hero));
            Assert.True(store.TryGet("ds1_farmboy", out var ds1));
            Assert.False(EquipmentResolver.IsDs2ArmorTemplate(store, ds1));

            // A drawn a4 body gets the a4 suit texture, keeping variant 01.
            var layers = EquipmentResolver.Resolve(store, resolver, hero,
                bodyModelOverride: "m_c_gah_amr_suit_ma_a4");
            var chest = Assert.Single(layers, l => l.SlotName == "es_chest");
            Assert.Equal(EquipmentResolver.Strategy.ChestTexture, chest.Strategy);
            Assert.Equal("b_c_gah_amr_suit_ma_a4_002_01", chest.OverrideBaseName);
            Assert.DoesNotContain(layers, l => l.OverrideBaseName?.StartsWith("b_c_pos_") == true);

            var boots = Assert.Single(layers, l => l.SlotName == "es_feet");
            Assert.Equal("m_c_gah_amr_boot_ma_type04_a", boots.MeshBaseName);
            Assert.Equal("b_c_gah_amr_boot_type04_002", boots.TextureBaseName);

            var helm = Assert.Single(layers, l => l.SlotName == "es_head");
            Assert.Equal("m_c_gah_amr_hlmt_hm_type19", helm.MeshBaseName);
            Assert.Equal("b_c_gah_amr_hlmt_type19_03", helm.TextureBaseName);

            var gloves = Assert.Single(layers, l => l.SlotName == "es_forearms");
            Assert.Equal("m_c_gah_amr_gntl_ma_type02_a", gloves.MeshBaseName);
            Assert.Equal("b_c_gah_amr_gntl_type02_002", gloves.TextureBaseName);

            // The elf template's race/skin variant token flows into the suit.
            Assert.True(store.TryGet("hero_elf_male", out var elf));
            var elfChest = Assert.Single(
                EquipmentResolver.Resolve(store, resolver, elf), l => l.SlotName == "es_chest");
            Assert.Equal("b_c_gah_amr_suit_ma_a1_002_11", elfChest.OverrideBaseName);
        }
        finally { tank.Dispose(); File.Delete(tmp); }
    }

    [Fact]
    public void Ds1FarmboyOverrideIsIgnoredForDs2HeroTemplate()
    {
        var store = new TemplateStore();
        store.RegisterFromGasText(Gas);
        Assert.True(store.TryGet("hero_human_male", out var hero));
        Assert.True(store.TryGet("ds1_farmboy", out var farmboy));
        var picker = new SiegeFX.Runtime.HeroVariantPicker
        {
            Gender = SiegeFX.Runtime.HeroGender.Boy,
            BodyTypeIdx = 1, FaceIdx = 2, HeadIdx = 1,
        };
        Assert.Null(picker.BuildOverride(store, hero!));
        var ov = picker.BuildOverride(store, farmboy!);
        Assert.NotNull(ov);
        Assert.Equal("m_c_gah_fb_pos_a2", ov!.ModelName);
        Assert.StartsWith("b_c_gah_fb_skin_", ov.SkinTextureName);
        Assert.StartsWith("b_c_pos_a2_", ov.ClothingTextureName);
    }
}
