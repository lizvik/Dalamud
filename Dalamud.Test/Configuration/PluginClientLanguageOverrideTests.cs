using System.Reflection;

using Dalamud.Configuration.Internal;
using Dalamud.Data;
using Dalamud.Game;
using Dalamud.Game.ClientState;
using Dalamud.IoC.Internal;
using Dalamud.Plugin.Internal.Types;
using Dalamud.Plugin.Services;

using Lumina.Data;

using Xunit;

namespace Dalamud.Test.Configuration;

/// <summary>
/// Tests for per-plugin client language overrides.
/// </summary>
public class PluginClientLanguageOverrideTests
{
    /// <summary>
    /// Verifies setting, reading (case-insensitively), updating, and clearing overrides.
    /// </summary>
    [Fact]
    public void SetGetAndClearOverrideIsCaseInsensitive()
    {
        var config = new DalamudConfiguration();

        Assert.Null(config.GetPluginClientLanguageOverride("GatherBuddyReborn"));
        Assert.Null(config.GetPluginClientLanguageOverride(null));
        Assert.Null(config.GetPluginClientLanguageOverride("   "));

        config.SetPluginClientLanguageOverride("GatherBuddyReborn", ClientLanguage.Japanese);
        Assert.Equal(ClientLanguage.Japanese, config.GetPluginClientLanguageOverride("GatherBuddyReborn"));
        Assert.Equal(ClientLanguage.Japanese, config.GetPluginClientLanguageOverride("gatherbuddyreborn"));

        config.SetPluginClientLanguageOverride("gatherbuddyreborn", ClientLanguage.English);
        Assert.Single(config.PluginClientLanguageOverrides);
        Assert.Equal(ClientLanguage.English, config.GetPluginClientLanguageOverride("GatherBuddyReborn"));

        config.SetPluginClientLanguageOverride("GATHERBUDDYREBORN", null);
        Assert.Empty(config.PluginClientLanguageOverrides);
        Assert.Null(config.GetPluginClientLanguageOverride("GatherBuddyReborn"));
    }

    /// <summary>
    /// Verifies that spoofing Japanese still falls back to Simplified Chinese Excel data even when English pack is loaded.
    /// </summary>
    [Fact]
    public void SpoofedJapaneseFallsBackToChineseExcelEvenWhenEnglishPackLoaded()
    {
        var selectedForJapanese = DataManager.SelectExcelLanguage(
            ClientLanguage.Japanese,
            static lang => lang == Language.English);
        var selectedForEnglish = DataManager.SelectExcelLanguage(
            ClientLanguage.English,
            static lang => lang == Language.English);
        var selectedForDefault = DataManager.SelectExcelLanguage(
            null,
            static lang => lang == Language.English);

        Assert.Equal(Language.ChineseSimplified, selectedForJapanese);
        Assert.Equal(Language.English, selectedForEnglish);
        Assert.Equal(Language.ChineseSimplified, selectedForDefault);
    }

    /// <summary>
    /// Verifies that plugin-scoped DataManager and ClientState services are registered as scoped ResolveVia providers accepting LocalPlugin.
    /// </summary>
    [Fact]
    public void PluginScopedLanguageServicesRegisterCleanly()
    {
        ServiceManager.CheckServiceTypeContracts(typeof(DataManager));
        ServiceManager.CheckServiceTypeContracts(typeof(DataManagerPluginScoped));
        ServiceManager.CheckServiceTypeContracts(typeof(ClientState));
        ServiceManager.CheckServiceTypeContracts(typeof(ClientStatePluginScoped));

        var container = new ServiceContainer();
        container.RegisterInterfaces(typeof(DataManager));
        container.RegisterInterfaces(typeof(DataManagerPluginScoped));
        container.RegisterInterfaces(typeof(ClientState));
        container.RegisterInterfaces(typeof(ClientStatePluginScoped));

        Assert.Equal(typeof(DataManagerPluginScoped), container.InterfaceToTypeMap[typeof(IDataManager)]);
        Assert.Equal(typeof(ClientStatePluginScoped), container.InterfaceToTypeMap[typeof(IClientState)]);

        Assert.True(typeof(DataManagerPluginScoped).IsDefined(typeof(ServiceManager.ScopedServiceAttribute)));
        Assert.True(typeof(ClientStatePluginScoped).IsDefined(typeof(ServiceManager.ScopedServiceAttribute)));

        Assert.NotNull(typeof(DataManagerPluginScoped).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
            [typeof(LocalPlugin)]));
        Assert.NotNull(typeof(ClientStatePluginScoped).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
            [typeof(LocalPlugin)]));
    }
}
