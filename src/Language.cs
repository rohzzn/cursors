namespace Cursors;

/// <summary>页面界面语言设置（中文 / English）。</summary>
internal static class Language
{
    public static bool UiEnglish { get; set; }

    public static void Set(string uiSaved)
    {
        UiEnglish = uiSaved switch
        {
            "en" or "english" => true,
            _ => false,
        };
    }

    public static string SaveUiValue => UiEnglish ? "en" : "zh";
}
