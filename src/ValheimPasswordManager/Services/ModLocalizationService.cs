using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ValheimPasswordManager.Services
{
    public sealed class ModLocalizationService
    {
        private static readonly MethodInfo GetSelectedLanguageMethod =
            AccessTools.Method(typeof(Localization), "GetSelectedLanguage");

        private static readonly Dictionary<string, string> SavePasswordPromptTranslations =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Chinese"] = "是否保存该密码？",
                ["Chinese_Trad"] = "是否儲存該密碼？",
                ["Czech"] = "Uložit toto heslo?",
                ["Danish"] = "Vil du gemme denne adgangskode?",
                ["Dutch"] = "Dit wachtwoord opslaan?",
                ["English"] = "Save this password?",
                ["Finnish"] = "Tallennetaanko tämä salasana?",
                ["French"] = "Enregistrer ce mot de passe ?",
                ["German"] = "Dieses Passwort speichern?",
                ["Greek"] = "Αποθήκευση αυτού του κωδικού πρόσβασης;",
                ["Hungarian"] = "Menti ezt a jelszót?",
                ["Italian"] = "Salvare questa password?",
                ["Japanese"] = "このパスワードを保存しますか？",
                ["Korean"] = "이 비밀번호를 저장할까요?",
                ["Norwegian"] = "Lagre dette passordet?",
                ["Polish"] = "Zapisać to hasło?",
                ["Portuguese_Brazilian"] = "Salvar esta senha?",
                ["Portuguese_European"] = "Guardar esta palavra-passe?",
                ["Russian"] = "Сохранить этот пароль?",
                ["Slovak"] = "Uložiť toto heslo?",
                ["Spanish"] = "¿Guardar esta contraseña?",
                ["Swedish"] = "Spara det här lösenordet?",
                ["Turkish"] = "Bu parola kaydedilsin mi?"
            };

        public string GetSavePasswordPromptForCurrentLanguage()
        {
            try
            {
                var localization = Localization.instance;
                var language = GetCurrentLanguage(localization);
                return GetSavePasswordPrompt(language);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"Failed to resolve localized prompt text safely: {ex}");
                return GetSavePasswordPrompt("English");
            }
        }

        private static string GetCurrentLanguage(Localization localization)
        {
            if (localization == null)
            {
                return "English";
            }

            var language = GetSelectedLanguageMethod?.Invoke(localization, null) as string;
            return string.IsNullOrWhiteSpace(language) ? "English" : language;
        }

        private static string GetSavePasswordPrompt(string language)
        {
            if (!string.IsNullOrWhiteSpace(language) && SavePasswordPromptTranslations.TryGetValue(language, out var translated))
            {
                return translated;
            }

            return SavePasswordPromptTranslations["English"];
        }
    }
}
