using JetBrains.Annotations;
using Multiplayer.Client.Desyncs;
using Multiplayer.Client.Util;
using Multiplayer.Common;
using UnityEngine;
using Verse;

namespace Multiplayer.Client
{
    public class DesyncedWindow : Window
    {
        const int NumButtons = 5;
        const float ButtonsWidth = 120 * NumButtons + 10 * (NumButtons - 1);

        public override Vector2 InitialSize => new(30 + 130 * NumButtons, 110);

        private string text;
        private readonly SaveableDesyncInfo desyncInfo;
        private float openedAt;
        private bool infoWritten;
        private bool rejoining;
        [CanBeNull] private SaveableDesyncInfo.HostInfo hostInfo;

        public DesyncedWindow(string text, SaveableDesyncInfo desyncInfo)
        {
            this.text = text;
            this.desyncInfo = desyncInfo;

            closeOnClickedOutside = false;
            closeOnAccept = false;
            closeOnCancel = false;
            absorbInputAroundWindow = true;
            openedAt = Time.realtimeSinceStartup;

            layer = WindowLayer.Super;

#if DEBUG
            doCloseX = true;
#endif
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Small;

            Text.Anchor = TextAnchor.UpperCenter;
            var label = "MpDesynced".Translate();
            if (MpVersion.IsDebug || Prefs.DevMode) label += "\n" + text;
            else label += "\n" + "MpDesyncedSubtitle".Translate();
            Widgets.Label(new Rect(0, 0, inRect.width, 40), label);
            Text.Anchor = TextAnchor.UpperLeft;

            var buttonsRect = new Rect((inRect.width - ButtonsWidth) / 2, 40, ButtonsWidth, 35);

            GUI.BeginGroup(buttonsRect);

            float x = 0;
            if (Widgets.ButtonText(new Rect(x, 0, 120, 35), "MpTryResync".Translate()) && !rejoining)
            {
                rejoining = true;
                Log.Message("Multiplayer: requesting rejoin");
                Rejoiner.DoRejoin();
            }

            x += 120 + 10;

            if (Widgets.ButtonText(new Rect(x, 0, 120, 35), "Save".Translate()))
                Find.WindowStack.Add(new SaveGameWindow(Multiplayer.session.gameName) { layer = WindowLayer.Super });
            x += 120 + 10;

            if (Widgets.ButtonText(new Rect(x, 0, 120, 35), "MpChatButton".Translate()))
                Find.WindowStack.Add(new ChatWindow
                {
                    closeOnClickedOutside = true,
                    absorbInputAroundWindow = true,
                    saveSize = false,
                    layer = WindowLayer.Super
                });
            x += 120 + 10;

            var openDesyncsFolder = MpUI.ButtonTextWithTip(
                new Rect(x, 0, 120, 35),
                "MpOpenDesyncFolder".Translate(),
                infoWritten ? null : "MpDesyncedWaiting".Translate() + MpUI.FixedEllipsis(), !infoWritten, 9793021
            );
            if (openDesyncsFolder)
                ShellOpenDirectory.Execute(Multiplayer.DesyncsDir);
            x += 120 + 10;

            if (Widgets.ButtonText(new Rect(x, 0, 120, 35), "Quit".Translate()))
            {
                WriteDesyncInfoOnce();
                MainMenuPatch.AskQuitToMainMenu();
            }

            GUI.EndGroup();
        }

        public void HandleHostDesyncInfo(SaveableDesyncInfo.HostInfo hostInfo)
        {
            this.hostInfo = hostInfo;
        }

        public override void WindowUpdate()
        {
            const float maxWait = 5f;

            var shouldWrite = hostInfo != null || Time.realtimeSinceStartup - openedAt > maxWait;
            if (shouldWrite && desyncInfo.ReadyToSave)
                WriteDesyncInfoOnce();
        }

        // Quit and rejoin close the desync window before its timed write of the desync zip.
        // An early write makes Save block the game until the mod and patch list and the replay copy are ready.
        public void WriteDesyncInfoOnce()
        {
            if (infoWritten) return;

            desyncInfo.Save(hostInfo);
            infoWritten = true;
        }
    }

}
