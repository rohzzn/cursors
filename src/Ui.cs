namespace Cursors;

/// <summary>
/// 界面文案（简体中文 / English）。仅包含展示给用户的文字，不含配置键、注册表键或数据标识。
/// 指针样式名称保留原始名称，不随页面语言翻译。
/// </summary>
internal static class Ui
{
    private static string Pick(string zh, string en) => Language.UiEnglish ? en : zh;

    // 顶部导航与常用按钮
    public static string BuiltIn => Pick("内置", "built in");
    public static string Community => Pick("社区", "community");
    public static string Mine => Pick("我的", "mine");
    public static string Update => Pick("更新", "update");
    public static string Search => Pick("搜索", "search");
    public static string Add => Pick("添加", "add");
    public static string Cancel => Pick("取消", "cancel");
    public static string Install => Pick("安装", "install");
    public static string Remove => Pick("移除", "remove");
    public static string Uninstall => Pick("卸载", "remove");
    public static string KeepIt => Pick("保留", "keep it");
    public static string UseIt => Pick("使用", "use it");
    public static string NothingFound => Pick("未找到", "nothing found");

    // 页面语言切换
    public static string LangButton => Pick("中", "EN");
    public static string LangChinese => "中文";
    public static string LangEnglish => "English";

    // 窗口标题
    public static string Title => "Cursors";
    public static string InstallTitle => Pick("安装 Cursors", "Install Cursors");
    public static string UninstallTitle => Pick("卸载 Cursors", "Remove Cursors");

    // 菜单与对话框
    public static string FromFiles => Pick("从文件…\tCtrl+O", "from files…\tCtrl+O");
    public static string FromLink => Pick("从链接…\tCtrl+L", "from a link…\tCtrl+L");
    public static string OpenPage => Pick("打开网页", "open its page");
    public static string OpenFolder => Pick("打开文件夹", "open the folder");
    public static string AddYourOwn => Pick("添加自己的指针", "add your own");
    public static string OpenFilter => Pick(
        "指针文件 (*.zip, *.inf, *.cur, *.ani)|*.zip;*.inf;*.cur;*.ani|所有文件 (*.*)|*.*",
        "pointers (*.zip, *.inf, *.cur, *.ani)|*.zip;*.inf;*.cur;*.ani|all files (*.*)|*.*");
    public static string AddFromLink => Pick("从链接添加", "add from a link");
    public static string LinkHint => Pick("指针页面，或 .zip、.cur、.ani 文件", "a page with pointers, or a .zip, .cur or .ani file");

    // 下载量
    public static string Downloads(int count) => Language.UiEnglish
        ? (count == 1 ? " download" : " downloads") : " 次下载";

    // 提示消息
    public static string StillGetting => Pick("上一个还在获取中", "still getting the last one");
    public static string GettingIt => Pick("正在获取…", "getting it…");
    public static string NoPointersIn => Pick("“{0}” 中没有指针", "there are no pointers in \u201C{0}\u201D");
    public static string NotThereAnyMore => Pick("“{0}” 已不存在", "\u201C{0}\u201D isn't there any more");
    public static string CouldNotApply => Pick("无法将“{0}”应用到鼠标", "couldn't put \u201C{0}\u201D on your mouse");
    public static string NoPointersInThere => Pick("里面没有指针", "there are no pointers in there");
    public static string AlreadyHaveIt => Pick("你已经添加过这个了", "you already have that one");
    public static string CouldNotOpenFolder => Pick("无法打开文件夹", "couldn't open its folder");
    public static string CouldNotRemove => Pick("无法移除“{0}”", "couldn't remove \u201C{0}\u201D");
    public static string InstallFailedPortable => Pick("无法安装，将直接从当前位置运行", "it couldn't be installed, so it runs from where it is");
    public static string ThatIsTheNewOne => Pick("已更新到新版本", "that's the new one");
    public static string InStartMenu => Pick("可在开始菜单中找到它", "you'll find it in your start menu");
    public static string ItsGone => Pick("已卸载", "it's gone");
    public static string StillInUse => Pick("部分文件仍在使用，请重试", "some of it is still in use. try it again");
    public static string BackToBeforeWithAdded => Pick("鼠标指针将恢复原样，你添加的指针包会移入回收站", "your mouse goes back to how it was, and the ones you added go to the recycle bin");
    public static string BackToBefore => Pick("鼠标指针将恢复为之前的样子", "your mouse goes back to how it was before");
    public static string UpdateFailed => Pick("更新失败，请稍后重试", "the update didn't get through, try it again later");
    public static string NotWhatWasReleased => Pick("与发布版本的校验值不一致", "not what was released");

    // 链接导入错误
    public static string PageNotFound => Pick("该页面不存在", "that page isn't there");
    public static string TooLarge => Pick("文件过大，不可能是指针包", "that's too large to be a set of pointers");
    public static string NotALink => Pick("这不是有效的链接", "that isn't a link");
    public static string NoPointersBehindLink => Pick("该链接背后没有指针文件", "there are no pointers behind that link");
    public static string CouldNotGetFromLink => Pick("无法从该链接获取内容", "couldn't get anything from that link");
    public static string NoPointersOnPage => Pick("该页面上没有指针", "there are no pointers on that page");
    public static string SiteCannotServe => Pick("网站暂时无法提供下载 ({0})", "the site can't give it out right now ({0})");
    public static string SiteTimedOut => Pick("网站响应超时", "the site took too long to answer");
    public static string NoInternet => Pick("当前无法连接网络", "can't reach the internet right now");
    public static string InsecureConnection => Pick("无法安全地连接到该网站", "couldn't connect to that site safely");
    public static string DownloadFailed => Pick("下载失败", "the download didn't work");

    // exe 属性、快捷方式与内部异常（程序集属性只能用常量）
    public const string Description = "Windows 一键指针包";
    public static string NoMemory => Pick("内存不足，无法创建 {0} × {1} 的窗口", "No memory for a window of {0} by {1}");
}
