using System.Globalization;

namespace KeyboardLayoutSwitcher;

internal static class Localization
{
    private static readonly IReadOnlyDictionary<string, string> English = new Dictionary<string, string>
    {
        ["activate"] = "Resume",
        ["pause"] = "Pause",
        ["startup"] = "Start with Windows",
        ["startMinimized"] = "Start minimized",
        ["trayActivate"] = "▶ Enable automatic switching",
        ["trayPause"] = "⏸ Pause automatic switching",
        ["show"] = "Show",
        ["exit"] = "Exit",
        ["active"] = "Active",
        ["paused"] = "Paused",
        ["themeMenu"] = "Theme",
        ["themeSystem"] = "System",
        ["themeLight"] = "Light",
        ["themeDark"] = "Dark",
        ["themeTooltip"] = "Theme: {0} (click to switch)",
        ["refreshTooltip"] = "Refresh keyboards and layouts",
        ["detectTitle"] = "Detect a keyboard",
        ["detectPrompt"] = "Press any key on a physical keyboard to identify or add it.",
        ["detectDetectedConfigured"] = "Detected: {0} (already configured below)",
        ["detectDetectedNew"] = "New keyboard detected: {0}",
        ["chooseLayoutPlaceholder"] = "Choose a layout to add...",
        ["configuredKeyboards"] = "Configured keyboards",
        ["emptyState"] = "No keyboards configured yet.\nPress any key on one of your keyboards above to add it.",
        ["typingNow"] = "Typing now",
        ["connected"] = "Connected",
        ["disconnected"] = "Disconnected",
        ["renameTooltip"] = "Rename keyboard",
        ["deleteTooltip"] = "Remove keyboard",
        ["renamePromptTitle"] = "Rename keyboard",
        ["renamePromptMessage"] = "Custom name for this keyboard (leave empty to use the detected name):",
        ["ok"] = "OK",
        ["cancel"] = "Cancel",
        ["deleteConfirmation"] = "Remove the mapping for {0}?",
        ["deleteMappingTitle"] = "Remove mapping",
        ["layoutMissingOption"] = "Unavailable layout ({0})",
        ["startupErrorTitle"] = "Could not start",
        ["startupChangeErrorTitle"] = "Could not change automatic startup",
        ["startupRegistryError"] = "Could not open Windows startup configuration.",
        ["trayActive"] = "Keyboard Layout Switcher — Active",
        ["trayPaused"] = "Keyboard Layout Switcher — Paused",
        ["internalKeyboard"] = "Built-in keyboard",
        ["externalKeyboard"] = "External keyboard",
        ["bluetoothKeyboard"] = "Bluetooth keyboard",
        ["pnpIdentifier"] = "PnP device",
        ["unknownLanguage"] = "Language 0x{0:X4}"
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Translations =
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["es"] = Create(
                ("activate", "Activar"),
                ("pause", "Pausar"),
                ("startup", "Iniciar con Windows"),
                ("startMinimized", "Iniciar minimizado"),
                ("trayActivate", "▶ Activar cambio automático"),
                ("trayPause", "⏸ Pausar cambio automático"),
                ("show", "Mostrar"),
                ("exit", "Salir"),
                ("active", "Activo"),
                ("paused", "Pausado"),
                ("themeMenu", "Tema"),
                ("themeSystem", "Sistema"),
                ("themeLight", "Claro"),
                ("themeDark", "Oscuro"),
                ("themeTooltip", "Tema: {0} (clic para cambiar)"),
                ("refreshTooltip", "Actualizar teclados y layouts"),
                ("detectTitle", "Detectar teclado"),
                ("detectPrompt", "Presioná cualquier tecla en un teclado físico para identificarlo o agregarlo."),
                ("detectDetectedConfigured", "Detectado: {0} (ya configurado abajo)"),
                ("detectDetectedNew", "Teclado nuevo detectado: {0}"),
                ("chooseLayoutPlaceholder", "Elegí un layout para agregarlo..."),
                ("configuredKeyboards", "Teclados configurados"),
                ("emptyState", "Todavía no hay teclados configurados.\nPresioná una tecla en alguno de tus teclados para agregarlo."),
                ("typingNow", "Escribiendo"),
                ("connected", "Conectado"),
                ("disconnected", "Desconectado"),
                ("renameTooltip", "Renombrar teclado"),
                ("deleteTooltip", "Quitar teclado"),
                ("renamePromptTitle", "Renombrar teclado"),
                ("renamePromptMessage", "Nombre personalizado para este teclado (dejalo vacío para usar el nombre detectado):"),
                ("ok", "Aceptar"),
                ("cancel", "Cancelar"),
                ("deleteConfirmation", "¿Quitar la asignación de {0}?"),
                ("deleteMappingTitle", "Quitar asignación"),
                ("layoutMissingOption", "Layout no disponible ({0})"),
                ("startupErrorTitle", "No se pudo iniciar"),
                ("startupChangeErrorTitle", "No se pudo cambiar el inicio automático"),
                ("startupRegistryError", "No se pudo abrir la configuración de inicio de Windows."),
                ("trayActive", "Keyboard Layout Switcher — Activo"),
                ("trayPaused", "Keyboard Layout Switcher — Pausado"),
                ("internalKeyboard", "Teclado interno"),
                ("externalKeyboard", "Teclado externo"),
                ("bluetoothKeyboard", "Teclado Bluetooth"),
                ("pnpIdentifier", "Dispositivo PnP"),
                ("unknownLanguage", "Idioma 0x{0:X4}")),
            ["fr"] = Create(
                ("activate", "Activer"), ("pause", "Pause"), ("startup", "Démarrer avec Windows"),
                ("startMinimized", "Démarrer réduit"), ("show", "Afficher"), ("exit", "Quitter"),
                ("active", "Actif"), ("paused", "En pause"), ("detectTitle", "Détecter un clavier"),
                ("configuredKeyboards", "Claviers configurés"), ("typingNow", "Saisie en cours"),
                ("connected", "Connecté"), ("disconnected", "Déconnecté"),
                ("themeMenu", "Thème"), ("themeSystem", "Système"), ("themeLight", "Clair"), ("themeDark", "Sombre")),
            ["de"] = Create(
                ("activate", "Aktivieren"), ("pause", "Pause"), ("startup", "Mit Windows starten"),
                ("startMinimized", "Minimiert starten"), ("show", "Anzeigen"), ("exit", "Beenden"),
                ("active", "Aktiv"), ("paused", "Pausiert"), ("detectTitle", "Tastatur erkennen"),
                ("configuredKeyboards", "Konfigurierte Tastaturen"), ("typingNow", "Aktiv"),
                ("connected", "Verbunden"), ("disconnected", "Getrennt"),
                ("themeMenu", "Design"), ("themeSystem", "System"), ("themeLight", "Hell"), ("themeDark", "Dunkel")),
            ["it"] = Create(
                ("activate", "Attiva"), ("pause", "Pausa"), ("startup", "Avvia con Windows"),
                ("startMinimized", "Avvia minimizzato"), ("show", "Mostra"), ("exit", "Esci"),
                ("active", "Attivo"), ("paused", "In pausa"), ("detectTitle", "Rileva tastiera"),
                ("configuredKeyboards", "Tastiere configurate"), ("typingNow", "In uso"),
                ("connected", "Connessa"), ("disconnected", "Disconnessa"),
                ("themeMenu", "Tema"), ("themeSystem", "Sistema"), ("themeLight", "Chiaro"), ("themeDark", "Scuro")),
            ["pt"] = Create(
                ("activate", "Ativar"), ("pause", "Pausar"), ("startup", "Iniciar com o Windows"),
                ("startMinimized", "Iniciar minimizado"), ("show", "Mostrar"), ("exit", "Sair"),
                ("active", "Ativo"), ("paused", "Pausado"), ("detectTitle", "Detectar teclado"),
                ("configuredKeyboards", "Teclados configurados"), ("typingNow", "Digitando"),
                ("connected", "Conectado"), ("disconnected", "Desconectado"),
                ("themeMenu", "Tema"), ("themeSystem", "Sistema"), ("themeLight", "Claro"), ("themeDark", "Escuro")),
            ["ja"] = Create(
                ("activate", "再開"), ("pause", "一時停止"), ("startup", "Windows と同時に起動"),
                ("startMinimized", "最小化して起動"), ("show", "表示"), ("exit", "終了"),
                ("active", "有効"), ("paused", "一時停止"), ("detectTitle", "キーボードを検出"),
                ("configuredKeyboards", "設定済みキーボード"), ("typingNow", "入力中"),
                ("connected", "接続済み"), ("disconnected", "未接続"),
                ("themeMenu", "テーマ"), ("themeSystem", "システム"), ("themeLight", "ライト"), ("themeDark", "ダーク")),
            ["ko"] = Create(
                ("activate", "재개"), ("pause", "일시 중지"), ("startup", "Windows와 함께 시작"),
                ("startMinimized", "최소화하여 시작"), ("show", "표시"), ("exit", "종료"),
                ("active", "활성"), ("paused", "일시 중지"), ("detectTitle", "키보드 감지"),
                ("configuredKeyboards", "설정된 키보드"), ("typingNow", "입력 중"),
                ("connected", "연결됨"), ("disconnected", "연결 끊김"),
                ("themeMenu", "테마"), ("themeSystem", "시스템"), ("themeLight", "라이트"), ("themeDark", "다크")),
            ["ru"] = Create(
                ("activate", "Включить"), ("pause", "Пауза"), ("startup", "Запускать с Windows"),
                ("startMinimized", "Запускать свёрнутым"), ("show", "Показать"), ("exit", "Выход"),
                ("active", "Активно"), ("paused", "Приостановлено"), ("detectTitle", "Определить клавиатуру"),
                ("configuredKeyboards", "Настроенные клавиатуры"), ("typingNow", "Ввод"),
                ("connected", "Подключено"), ("disconnected", "Отключено"),
                ("themeMenu", "Тема"), ("themeSystem", "Система"), ("themeLight", "Светлая"), ("themeDark", "Тёмная")),
            ["zh-Hans"] = Create(
                ("activate", "启用"), ("pause", "暂停"), ("startup", "随 Windows 启动"),
                ("startMinimized", "最小化启动"), ("show", "显示"), ("exit", "退出"),
                ("active", "已启用"), ("paused", "已暂停"), ("detectTitle", "检测键盘"),
                ("configuredKeyboards", "已配置的键盘"), ("typingNow", "正在输入"),
                ("connected", "已连接"), ("disconnected", "已断开"),
                ("themeMenu", "主题"), ("themeSystem", "跟随系统"), ("themeLight", "浅色"), ("themeDark", "深色")),
            ["zh-Hant"] = Create(
                ("activate", "啟用"), ("pause", "暫停"), ("startup", "隨 Windows 啟動"),
                ("startMinimized", "最小化啟動"), ("show", "顯示"), ("exit", "結束"),
                ("active", "使用中"), ("paused", "已暫停"), ("detectTitle", "偵測鍵盤"),
                ("configuredKeyboards", "已設定的鍵盤"), ("typingNow", "正在輸入"),
                ("connected", "已連線"), ("disconnected", "已中斷"),
                ("themeMenu", "主題"), ("themeSystem", "系統"), ("themeLight", "淺色"), ("themeDark", "深色"))
        };

    public static string Get(string key)
    {
        var cultureName = CultureInfo.InstalledUICulture.Name;
        if (Translations.TryGetValue(cultureName, out var exact) && exact.TryGetValue(key, out var exactValue))
        {
            return exactValue;
        }

        var language = cultureName.Split('-', StringSplitOptions.RemoveEmptyEntries)[0];
        if (Translations.TryGetValue(language, out var languageTranslation) && languageTranslation.TryGetValue(key, out var value))
        {
            return value;
        }

        return English.TryGetValue(key, out var englishValue) ? englishValue : key;
    }

    public static string Format(string key, params object[] arguments) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), arguments);

    private static IReadOnlyDictionary<string, string> Create(params (string Key, string Value)[] entries) =>
        entries.ToDictionary(entry => entry.Key, entry => entry.Value, StringComparer.OrdinalIgnoreCase);
}
