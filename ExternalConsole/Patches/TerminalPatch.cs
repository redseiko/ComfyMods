namespace ExternalConsole;

using HarmonyLib;

[HarmonyPatch(typeof(Terminal))]
static class TerminalPatch {
  [HarmonyPostfix]
  [HarmonyPatch(nameof(Terminal.AddString), typeof(string))]
  static void AddStringPostfix(Terminal __instance, string text) {
    if (CommandOutputLogger.IsExecutingCommand && __instance == Console.m_instance) {
      CommandOutputLogger.OnTerminalAddString(text);
    }
  }
}
