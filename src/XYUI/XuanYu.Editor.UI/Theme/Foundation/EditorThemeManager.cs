using Avalonia;
using Avalonia.Styling;

namespace XuanYu.Editor.UI;

public enum EditorThemeMode
{
    System,
    Light,
    Dark
}

public static class EditorThemeManager
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "XuanYuEngine", "Editor", "theme.json");

    private static Application? _application;

    public static EditorThemeMode Mode { get; private set; } = EditorThemeMode.System;

    public static event Action? ModeChanged;

    public static void Initialize(Application application)
    {
        _application = application;
        Mode = Load();
        application.ActualThemeVariantChanged += OnActualThemeVariantChanged;
        application.RequestedThemeVariant = RequestedVariant(Mode);
        ApplyColors();
    }

    public static void SetMode(EditorThemeMode mode)
    {
        if (Mode == mode) return;

        Mode = mode;
        Save();
        if (_application is not null)
        {
            _application.RequestedThemeVariant = RequestedVariant(mode);
            ApplyColors();
        }
        ModeChanged?.Invoke();
    }

    private static void OnActualThemeVariantChanged(object? sender, EventArgs e) =>
        ApplyColors();

    private static void ApplyColors()
    {
        if (_application is not null)
            EditorTheme.Configure(_application.ActualThemeVariant == ThemeVariant.Dark);
    }

    private static ThemeVariant RequestedVariant(EditorThemeMode mode) => mode switch
    {
        EditorThemeMode.Light => ThemeVariant.Light,
        EditorThemeMode.Dark => ThemeVariant.Dark,
        _ => ThemeVariant.Default
    };

    private static EditorThemeMode Load()
    {
        if (File.Exists(FilePath))
        {
            try
            {
                if (Enum.TryParse(File.ReadAllText(FilePath).Trim(), true, out EditorThemeMode stored) &&
                    Enum.IsDefined(stored))
                    return stored;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                Console.WriteLine($"[主题设置] 读取失败，使用默认模式：{error.Message}");
            }
        }

        return Environment.GetEnvironmentVariable("XYE_UI_THEME")?.ToUpperInvariant() switch
        {
            "DARK" => EditorThemeMode.Dark,
            "LIGHT" => EditorThemeMode.Light,
            _ => EditorThemeMode.System
        };
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, Mode.ToString());
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"[主题设置] 保存失败：{error.Message}");
        }
    }
}
