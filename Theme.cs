using System.Drawing;

namespace KeyboardLayoutSwitcher;

internal sealed class ThemePalette
{
    public bool IsDark { get; init; }

    public Color WindowBack { get; init; }
    public Color TitleBarBack { get; init; }
    public Color TitleBarText { get; init; }

    public Color CardBack { get; init; }
    public Color CardBorder { get; init; }

    public Color DetectCardBack { get; init; }
    public Color DetectCardBorder { get; init; }
    public bool DetectCardDashed { get; init; }
    public bool DetectIconOnRight { get; init; }
    public Color DetectIconColor { get; init; }

    public Color ActiveRowBack { get; init; }
    public Color ActiveRowBorder { get; init; }

    public Color TextPrimary { get; init; }
    public Color TextSecondary { get; init; }
    public Color TextMuted { get; init; }
    public Color AccentBlue { get; init; }

    public bool StatusHeaderHasPill { get; init; }
    public bool StatusHeaderGlow { get; init; }
    public Color StatusActiveBack { get; init; }
    public Color StatusActiveDot { get; init; }
    public Color StatusActiveText { get; init; }
    public Color StatusPausedBack { get; init; }
    public Color StatusPausedDot { get; init; }
    public Color StatusPausedText { get; init; }

    public bool ConnectedBadgeShowsDot { get; init; }
    public Color BadgeConnectedBack { get; init; }
    public Color BadgeConnectedBorder { get; init; }
    public Color BadgeConnectedDot { get; init; }
    public Color BadgeConnectedText { get; init; }

    public Color BadgeTypingBack { get; init; }
    public Color BadgeTypingBorder { get; init; }
    public Color BadgeTypingDot { get; init; }
    public Color BadgeTypingText { get; init; }

    public Color BadgeDisconnectedBack { get; init; }
    public Color BadgeDisconnectedBorder { get; init; }
    public Color BadgeDisconnectedText { get; init; }

    public Color ButtonBack { get; init; }
    public Color ButtonHoverBack { get; init; }
    public Color ButtonPressedBack { get; init; }
    public Color ButtonBorder { get; init; }
    public Color ButtonText { get; init; }
    public Color ButtonIcon { get; init; }

    public bool IconButtonHasBorder { get; init; }
    public Color IconButtonBack { get; init; }
    public Color IconButtonHoverBack { get; init; }
    public Color IconButtonPressedBack { get; init; }
    public Color IconButtonBorder { get; init; }
    public Color IconButtonIcon { get; init; }
    public Color IconButtonHoverIcon { get; init; }

    public Color ComboBack { get; init; }
    public Color ComboHoverBack { get; init; }
    public Color ComboBorder { get; init; }
    public Color ComboHoverBorder { get; init; }
    public Color ComboText { get; init; }
    public Color ComboChevron { get; init; }
    public Color ComboPopupBack { get; init; }
    public Color ComboPopupBorder { get; init; }
    public Color ComboPopupHoverBack { get; init; }
    public Color ComboPopupSelectedBack { get; init; }

    public Color ToggleOnTrack { get; init; }
    public Color ToggleOnHoverTrack { get; init; }
    public Color ToggleOffTrack { get; init; }
    public Color ToggleOffBorder { get; init; }
    public Color ToggleThumbOn { get; init; }
    public Color ToggleThumbOff { get; init; }

    public Color IconBluetooth { get; init; }
    public Color IconInternal { get; init; }
    public Color IconExternal { get; init; }

    public Color InputBack { get; init; }
    public Color InputBorder { get; init; }

    public static ThemePalette Light { get; } = new()
    {
        IsDark = false,

        WindowBack = Color.FromArgb(243, 245, 248),
        TitleBarBack = Color.FromArgb(243, 245, 248),
        TitleBarText = Color.FromArgb(24, 28, 32),

        CardBack = Color.FromArgb(255, 255, 255),
        CardBorder = Color.FromArgb(220, 226, 234),

        DetectCardBack = Color.FromArgb(234, 240, 247),
        DetectCardBorder = Color.FromArgb(210, 220, 232),
        DetectCardDashed = false,
        DetectIconOnRight = false,
        DetectIconColor = Color.FromArgb(56, 102, 148),

        ActiveRowBack = Color.FromArgb(238, 249, 242),
        ActiveRowBorder = Color.FromArgb(146, 211, 168),

        TextPrimary = Color.FromArgb(24, 28, 32),
        TextSecondary = Color.FromArgb(88, 98, 110),
        TextMuted = Color.FromArgb(116, 125, 136),
        AccentBlue = Color.FromArgb(0, 103, 192),

        StatusHeaderHasPill = true,
        StatusHeaderGlow = false,
        StatusActiveBack = Color.FromArgb(220, 243, 227),
        StatusActiveDot = Color.FromArgb(28, 166, 76),
        StatusActiveText = Color.FromArgb(21, 122, 56),
        StatusPausedBack = Color.FromArgb(253, 239, 218),
        StatusPausedDot = Color.FromArgb(217, 119, 6),
        StatusPausedText = Color.FromArgb(174, 86, 6),

        ConnectedBadgeShowsDot = false,
        BadgeConnectedBack = Color.FromArgb(220, 243, 227),
        BadgeConnectedBorder = Color.FromArgb(196, 232, 207),
        BadgeConnectedDot = Color.FromArgb(28, 166, 76),
        BadgeConnectedText = Color.FromArgb(21, 122, 56),

        BadgeTypingBack = Color.FromArgb(207, 239, 218),
        BadgeTypingBorder = Color.FromArgb(136, 206, 160),
        BadgeTypingDot = Color.FromArgb(22, 148, 66),
        BadgeTypingText = Color.FromArgb(16, 110, 49),

        BadgeDisconnectedBack = Color.FromArgb(236, 239, 243),
        BadgeDisconnectedBorder = Color.FromArgb(216, 222, 229),
        BadgeDisconnectedText = Color.FromArgb(106, 115, 126),

        ButtonBack = Color.FromArgb(255, 255, 255),
        ButtonHoverBack = Color.FromArgb(244, 247, 250),
        ButtonPressedBack = Color.FromArgb(234, 239, 244),
        ButtonBorder = Color.FromArgb(214, 220, 228),
        ButtonText = Color.FromArgb(28, 33, 39),
        ButtonIcon = Color.FromArgb(46, 54, 64),

        IconButtonHasBorder = true,
        IconButtonBack = Color.FromArgb(255, 255, 255),
        IconButtonHoverBack = Color.FromArgb(241, 245, 249),
        IconButtonPressedBack = Color.FromArgb(229, 235, 242),
        IconButtonBorder = Color.FromArgb(218, 224, 232),
        IconButtonIcon = Color.FromArgb(62, 72, 84),
        IconButtonHoverIcon = Color.FromArgb(24, 28, 32),

        ComboBack = Color.FromArgb(250, 251, 253),
        ComboHoverBack = Color.FromArgb(255, 255, 255),
        ComboBorder = Color.FromArgb(210, 217, 226),
        ComboHoverBorder = Color.FromArgb(166, 178, 192),
        ComboText = Color.FromArgb(28, 33, 39),
        ComboChevron = Color.FromArgb(90, 100, 112),
        ComboPopupBack = Color.FromArgb(255, 255, 255),
        ComboPopupBorder = Color.FromArgb(204, 212, 222),
        ComboPopupHoverBack = Color.FromArgb(238, 244, 250),
        ComboPopupSelectedBack = Color.FromArgb(224, 237, 250),

        ToggleOnTrack = Color.FromArgb(0, 103, 192),
        ToggleOnHoverTrack = Color.FromArgb(0, 90, 170),
        ToggleOffTrack = Color.FromArgb(243, 245, 248),
        ToggleOffBorder = Color.FromArgb(136, 146, 158),
        ToggleThumbOn = Color.FromArgb(255, 255, 255),
        ToggleThumbOff = Color.FromArgb(92, 102, 114),

        IconBluetooth = Color.FromArgb(40, 48, 58),
        IconInternal = Color.FromArgb(44, 52, 62),
        IconExternal = Color.FromArgb(44, 52, 62),

        InputBack = Color.FromArgb(255, 255, 255),
        InputBorder = Color.FromArgb(196, 204, 214)
    };

    public static ThemePalette Dark { get; } = new()
    {
        IsDark = true,

        WindowBack = Color.FromArgb(25, 32, 38),
        TitleBarBack = Color.FromArgb(25, 32, 38),
        TitleBarText = Color.FromArgb(236, 242, 248),

        CardBack = Color.FromArgb(35, 44, 52),
        CardBorder = Color.FromArgb(56, 68, 80),

        DetectCardBack = Color.FromArgb(32, 41, 49),
        DetectCardBorder = Color.FromArgb(62, 76, 89),
        DetectCardDashed = true,
        DetectIconOnRight = true,
        DetectIconColor = Color.FromArgb(92, 108, 122),

        ActiveRowBack = Color.FromArgb(29, 49, 44),
        ActiveRowBorder = Color.FromArgb(48, 122, 92),

        TextPrimary = Color.FromArgb(240, 245, 250),
        TextSecondary = Color.FromArgb(152, 166, 180),
        TextMuted = Color.FromArgb(124, 138, 152),
        AccentBlue = Color.FromArgb(86, 182, 247),

        StatusHeaderHasPill = false,
        StatusHeaderGlow = true,
        StatusActiveBack = Color.Transparent,
        StatusActiveDot = Color.FromArgb(46, 224, 128),
        StatusActiveText = Color.FromArgb(242, 246, 250),
        StatusPausedBack = Color.Transparent,
        StatusPausedDot = Color.FromArgb(245, 158, 11),
        StatusPausedText = Color.FromArgb(242, 246, 250),

        ConnectedBadgeShowsDot = true,
        BadgeConnectedBack = Color.FromArgb(28, 56, 48),
        BadgeConnectedBorder = Color.FromArgb(46, 102, 82),
        BadgeConnectedDot = Color.FromArgb(56, 222, 134),
        BadgeConnectedText = Color.FromArgb(118, 230, 170),

        BadgeTypingBack = Color.FromArgb(26, 70, 56),
        BadgeTypingBorder = Color.FromArgb(52, 148, 108),
        BadgeTypingDot = Color.FromArgb(66, 240, 148),
        BadgeTypingText = Color.FromArgb(148, 245, 192),

        BadgeDisconnectedBack = Color.FromArgb(45, 55, 65),
        BadgeDisconnectedBorder = Color.FromArgb(66, 79, 92),
        BadgeDisconnectedText = Color.FromArgb(148, 160, 174),

        ButtonBack = Color.FromArgb(37, 46, 54),
        ButtonHoverBack = Color.FromArgb(47, 58, 68),
        ButtonPressedBack = Color.FromArgb(30, 38, 45),
        ButtonBorder = Color.FromArgb(62, 75, 88),
        ButtonText = Color.FromArgb(234, 240, 246),
        ButtonIcon = Color.FromArgb(210, 220, 230),

        IconButtonHasBorder = false,
        IconButtonBack = Color.Transparent,
        IconButtonHoverBack = Color.FromArgb(50, 62, 74),
        IconButtonPressedBack = Color.FromArgb(40, 50, 60),
        IconButtonBorder = Color.Transparent,
        IconButtonIcon = Color.FromArgb(158, 172, 186),
        IconButtonHoverIcon = Color.FromArgb(240, 245, 250),

        ComboBack = Color.FromArgb(44, 54, 64),
        ComboHoverBack = Color.FromArgb(51, 63, 74),
        ComboBorder = Color.FromArgb(66, 80, 94),
        ComboHoverBorder = Color.FromArgb(90, 108, 126),
        ComboText = Color.FromArgb(234, 240, 246),
        ComboChevron = Color.FromArgb(162, 176, 190),
        ComboPopupBack = Color.FromArgb(35, 44, 52),
        ComboPopupBorder = Color.FromArgb(68, 82, 96),
        ComboPopupHoverBack = Color.FromArgb(50, 62, 74),
        ComboPopupSelectedBack = Color.FromArgb(40, 74, 82),

        ToggleOnTrack = Color.FromArgb(44, 197, 179),
        ToggleOnHoverTrack = Color.FromArgb(56, 212, 194),
        ToggleOffTrack = Color.FromArgb(38, 48, 57),
        ToggleOffBorder = Color.FromArgb(80, 95, 110),
        ToggleThumbOn = Color.FromArgb(22, 30, 36),
        ToggleThumbOff = Color.FromArgb(148, 162, 176),

        IconBluetooth = Color.FromArgb(86, 182, 247),
        IconInternal = Color.FromArgb(167, 139, 250),
        IconExternal = Color.FromArgb(56, 189, 248),

        InputBack = Color.FromArgb(42, 52, 62),
        InputBorder = Color.FromArgb(68, 82, 96)
    };

    public static ThemePalette Resolve(ThemeMode mode) => mode switch
    {
        ThemeMode.Light => Light,
        ThemeMode.Dark => Dark,
        _ => NativeMethods.IsSystemDarkMode() ? Dark : Light
    };
}
