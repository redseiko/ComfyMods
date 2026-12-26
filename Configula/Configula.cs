namespace Configula;

using System.Reflection;

using BepInEx;

using ConfigurationManager;

using HarmonyLib;

using static PluginConfig;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
[BepInDependency(ConfigurationManager.GUID, BepInDependency.DependencyFlags.HardDependency)]
public sealed class Configula : BaseUnityPlugin {
  public const string PluginGuid = "redseiko.valheim.configula";
  public const string PluginName = "Configula";
  public const string PluginVersion = "1.3.0";

  void Awake() {
    BindConfig(Config);

    if (IsModEnabled.Value) {
      ConfigulaManager.BindSettingDrawHandlers();

      Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), harmonyInstanceId: PluginGuid);
    }
  }
}
