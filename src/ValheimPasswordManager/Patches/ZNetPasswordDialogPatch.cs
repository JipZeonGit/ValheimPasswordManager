using HarmonyLib;

namespace ValheimPasswordManager.Patches
{
    [HarmonyPatch(typeof(ZNet), "RPC_ClientHandshake")]
    internal static class ZNetClientHandshakePatch
    {
        // Patch point: this is where the vanilla password dialog is shown if the target server
        // reports that it requires a password. We inject our extra UI only after the original
        // dialog exists, so the mod safely augments the vanilla screen instead of replacing it.
        private static void Postfix(ZNet __instance, bool needPassword)
        {
            if (!needPassword)
            {
                return;
            }

            Plugin.DialogController.OnPasswordDialogShown(__instance);
        }
    }

    [HarmonyPatch(typeof(ZNet), "OnPasswordEntered")]
    internal static class ZNetPasswordSubmitPatch
    {
        // Patch point: the original method hides the dialog and sends the password to the server.
        // We intercept it to optionally save a new password first, then continue the original flow.
        private static bool Prefix(ZNet __instance, string pwd)
        {
            return Plugin.DialogController.ShouldAllowOriginalSubmit(__instance, pwd);
        }
    }
}
