namespace Chatter;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

using ComfyLib;

using HarmonyLib;

using Splatform;

using UnityEngine;

using static PluginConfig;

[HarmonyPatch(typeof(Chat))]
static class ChatPatch {
  [HarmonyPostfix]
  [HarmonyPatch(nameof(Chat.Awake))]
  static void AwakePostfix(Chat __instance) {
    __instance.StartCoroutine(DelayedAwakePostfix());
  }

  static IEnumerator DelayedAwakePostfix() {
    while (!Hud.m_instance) {
      yield return null;
    }

    Chat chat = Chat.m_instance;
    ContentRowManager.MessageRows.ClearItems();

    ChatPanelController.VanillaInputField = chat.m_input;
    ChatPanelController.ToggleChatter(chat, IsModEnabled.Value);

    SetupWorldText(chat);
  }

  static void SetupWorldText(Chat chat) {
    chat.m_worldTextBase = WorldTextUtils.CreateWorldTextTemplate(chat.m_worldTextBase.transform.parent);
    chat.m_worldTextBase.SetActive(false);
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Chat.InputText))]
  static IEnumerable<CodeInstruction> InputTextTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(new CodeMatch(OpCodes.Ldstr, "say "))
        .ThrowIfInvalid($"Could not patch Chat.InputText()! (prefix-say)")
        .Advance(offset: 1)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ChatPatch), nameof(PrefixSayDelegate))))
        .InstructionEnumeration();
  }

  static string PrefixSayDelegate(string value) {
    return IsModEnabled.Value ? ChatTextInputUtils.ChatTextInputPrefix : value;
  }

  [HarmonyPatch]
  static class OnNewChatMessageDelegatePatch {
    static Type _delegateType;

    [HarmonyTargetMethod]
    static MethodBase DelegateMethod() {
      _delegateType = AccessTools.Inner(typeof(Chat), "<>c__DisplayClass12_0");
      return AccessTools.Method(_delegateType, "<OnNewChatMessage>g__OnCheckPermissionAsyncCompleted|0");
    }

    [HarmonyTranspiler]
    static IEnumerable<CodeInstruction> DelegateTranspiler(
        IEnumerable<CodeInstruction> instructions, ILGenerator generator) {
      FieldInfo chatField = AccessTools.Field(_delegateType, "<>4__this");
      FieldInfo senderIdField = AccessTools.Field(_delegateType, "senderID");
      FieldInfo posField = AccessTools.Field(_delegateType, "pos");
      FieldInfo typeField = AccessTools.Field(_delegateType, "type");
      FieldInfo senderField = AccessTools.Field(_delegateType, "sender");
      FieldInfo textField = AccessTools.Field(_delegateType, "text");

      return new CodeMatcher(instructions, generator)
          .Start()
          .MatchStartForward(
              new CodeMatch(
                  OpCodes.Call,
                  AccessTools.Method(
                      typeof(Terminal),
                      nameof(Terminal.AddString),
                      [typeof(PlatformUserID), typeof(string), typeof(Talker.Type), typeof(bool)])))
          .ThrowIfInvalid("Could not patch Chat.OnNewChatMessage() delegate! (terminal-add-string)")
          .CreateLabelOffset(offset: 1, out Label skipAddStringLabel)
          .Start()
          .MatchStartForward(
              new CodeMatch(OpCodes.Ldarg_0),
              new CodeMatch(OpCodes.Ldfld, typeField),
              new CodeMatch(OpCodes.Ldc_I4_3),
              new CodeMatch(OpCodes.Beq))
          .ThrowIfInvalid("Could not patch Chat.OnNewChatMessage() delegate! (check-ping-start)")
          .ExtractLabels(out List<Label> checkPingLabels)
          .Insert(
              new CodeInstruction(OpCodes.Ldarg_0),
              new CodeInstruction(OpCodes.Ldfld, chatField),
              new CodeInstruction(OpCodes.Ldarg_0),
              new CodeInstruction(OpCodes.Ldfld, senderIdField),
              new CodeInstruction(OpCodes.Ldarg_0),
              new CodeInstruction(OpCodes.Ldfld, posField),
              new CodeInstruction(OpCodes.Ldarg_0),
              new CodeInstruction(OpCodes.Ldfld, typeField),
              new CodeInstruction(OpCodes.Ldarg_0),
              new CodeInstruction(OpCodes.Ldfld, senderField),
              new CodeInstruction(OpCodes.Ldarg_0),
              new CodeInstruction(OpCodes.Ldfld, textField),
              new CodeInstruction(
                  OpCodes.Call,
                  AccessTools.Method(typeof(OnNewChatMessageDelegatePatch), nameof(AddChatMessageDelegate))),
              new CodeInstruction(OpCodes.Brfalse, skipAddStringLabel))
          .AddLabels(checkPingLabels)
          .InstructionEnumeration();
    }

    static bool AddChatMessageDelegate(
        Chat chat, long senderId, Vector3 position, Talker.Type type, UserInfo sender, string text) {
      if (IsModEnabled.Value) {
        ChatMessage message = new() {
          MessageType = ChatMessageUtils.GetChatMessageType(type),
          Timestamp = DateTime.Now,
          SenderId = senderId,
          Position = position,
          TalkerType = type,
          Username = sender.Name,
          Text = text,
        };

        if (ChatMessageUtils.AddChatMessage(message) && type != Talker.Type.Ping) {
          chat.m_hideTimer = 0f;
        }

        if (type != Talker.Type.Ping) {
          ChatMessageUtils.IsChatMessageQueued = true;
          chat.AddString(sender.UserId, text, type, false);
          ChatMessageUtils.IsChatMessageQueued = false;
        }

        return false;
      }

      return true;
    }
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Chat.Update))]
  static IEnumerable<CodeInstruction> UpdateTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Chat), nameof(Chat.m_hideTimer))),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Chat), nameof(Chat.m_hideDelay))),
            new CodeMatch(OpCodes.Clt),
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(GameObject), nameof(GameObject.SetActive))))
        .ThrowIfInvalid("Could not patch Chat.Update()! (hide-chat-panel)")
        .Advance(offset: 6)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldfld, AccessTools.Field(typeof(Chat), nameof(Chat.m_hideTimer))),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ChatPatch), nameof(HideChatPanelDelegate))))

        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Terminal), nameof(Terminal.m_input))),
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Component), "get_gameObject")),
            new CodeMatch(OpCodes.Ldc_I4_1),
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(GameObject), nameof(GameObject.SetActive))),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(
                OpCodes.Call,
                AccessTools.Method(typeof(Chat), nameof(Chat.TryShowTextCommunicationRestrictedSystemPopup))),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(
                OpCodes.Ldfld, AccessTools.Field(typeof(Chat), nameof(Chat.m_doubleOpenForVirtualKeyboard))))
        .ThrowIfInvalid("Could not patch Chat.Update()! (enable-chat-panel)")
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ChatPatch), nameof(EnableChatPanelDelegate))))

        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Terminal), nameof(Terminal.m_input))),
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(Component), "get_gameObject")),
            new CodeMatch(OpCodes.Ldc_I4_0),
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(GameObject), nameof(GameObject.SetActive))),
            new CodeMatch(OpCodes.Ldarg_0),
            new CodeMatch(OpCodes.Ldc_I4_0),
            new CodeMatch(OpCodes.Stfld, AccessTools.Field(typeof(Terminal), nameof(Terminal.m_focused))))
        .ThrowIfInvalid("Could not patch Chat.Update()! (disable-chat-panel)")
        .Advance(offset: 4)
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ChatPatch), nameof(DisableChatPanelDelegate))))
        .InstructionEnumeration();
  }

  static void HideChatPanelDelegate(float hideTimer) {
    if (IsModEnabled.Value && ChatPanelController.TryGetChatPanel(out ChatPanel chatPanel)) {
      bool isVisible = (hideTimer < HideChatPanelDelay.Value || Menu.IsVisible()) && !Hud.IsUserHidden();
      chatPanel.ShowOrHideChatPanel(isVisible);
    }
  }

  static void EnableChatPanelDelegate() {
    if (IsModEnabled.Value && ChatPanelController.TryGetChatPanel(out ChatPanel chatPanel)) {
      chatPanel.EnableOrDisableChatPanel(true);
    }
  }

  static bool DisableChatPanelDelegate(bool active) {
    if (IsModEnabled.Value) {
      if (!Menu.IsVisible() && ChatPanelController.TryGetChatPanel(out ChatPanel chatPanel)) {
        chatPanel.EnableOrDisableChatPanel(false);
      }

      return true;
    }

    return active;
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Chat.Update))]
  static void UpdatePostfix(Chat __instance) {
    if (!IsModEnabled.Value || !ChatPanelController.TryGetChatPanel(out ChatPanel chatPanel)) {
      return;
    }

    if (ScrollContentUpShortcut.Value.IsDown() && chatPanel.Panel.activeInHierarchy) {
      chatPanel.OffsetContentVerticalScrollPosition(ScrollContentOffsetInterval.Value);
      __instance.m_hideTimer = 0f;
    }

    if (ScrollContentDownShortcut.Value.IsDown()) {
      chatPanel.OffsetContentVerticalScrollPosition(-ScrollContentOffsetInterval.Value);
      __instance.m_hideTimer = 0f;
    }
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Chat.SendInput))]
  static IEnumerable<CodeInstruction> SendInputTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(GameObject), nameof(GameObject.SetActive))))
        .ThrowIfInvalid($"Could not patch Chat.SendInput()! (set-active)")
        .InsertAndAdvance(
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ChatPatch), nameof(DisableChatPanelDelegate))))
        .InstructionEnumeration();
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Chat.SendInput))]
  static void SendInputPostfix() {
    if (IsModEnabled.Value && ChatPanelController.TryGetChatPanel(out ChatPanel chatPanel)) {
      chatPanel.SetContentVerticalScrollPosition(0f);
    }
  }

  [HarmonyPostfix]
  [HarmonyPatch(nameof(Chat.HasFocus))]
  static void HasFocusPostfix(Chat __instance, ref bool __result) {
    if (IsModEnabled.Value && ChatPanelController.TryGetChatPanel(out ChatPanel chatPanel)) {
      __result = chatPanel.Panel.activeInHierarchy && __instance.m_input.isFocused;
    }
  }

  [HarmonyPrefix]
  [HarmonyPatch(nameof(Chat.AddInworldText))]
  static bool AddInworldTextPrefix(string text) {
    if (IsModEnabled.Value && FilterInWorldShoutText.Value) {
      return ChatMessageUtils.ShouldShowText(ChatMessageType.Shout, text);
    }

    return true;
  }

  [HarmonyTranspiler]
  [HarmonyPatch(nameof(Chat.AddInworldText))]
  static IEnumerable<CodeInstruction> AddInworldTextTranspiler(IEnumerable<CodeInstruction> instructions) {
    return new CodeMatcher(instructions)
        .Start()
        .MatchStartForward(
            new CodeMatch(OpCodes.Callvirt, AccessTools.Method(typeof(string), nameof(string.ToUpper))))
        .ThrowIfInvalid($"Could not patch Chat.AddInworldText()! (to-upper)")
        .SetInstructionAndAdvance(
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ChatPatch), nameof(ToUpperDelegate))))
        .InstructionEnumeration();
  }

  static string ToUpperDelegate(string text) {
    return IsModEnabled.Value ? text : text.ToUpper();
  }
}
