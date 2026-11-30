namespace FPSMonitor;

/// <summary>A foreground app that keeps drawing frames is treated as a game, unless it is a known desktop app.</summary>
public static class GameDetector
{
    const double MinFps = 10;

    // shortcut: fixed list of common non-game apps that also render continuously; add a user-editable list if people report misdetections.
    static readonly HashSet<string> NotGames = new(StringComparer.OrdinalIgnoreCase)
    {
        "FPSMonitor", "PresentMon", "explorer", "dwm", "ApplicationFrameHost", "SearchHost", "StartMenuExperienceHost",
        "ShellExperienceHost", "TextInputHost", "LockApp", "Taskmgr", "SystemSettings",
        "chrome", "msedge", "firefox", "opera", "opera_gx", "brave", "vivaldi", "iexplore",
        "Discord", "Spotify", "Telegram", "WhatsApp", "slack", "Teams", "ms-teams", "Zoom", "Claude", "ChatGPT",
        "steam", "steamwebhelper", "EpicGamesLauncher", "RiotClientUx", "RiotClientServices", "Battle.net",
        "EADesktop", "GalaxyClient", "UbisoftConnect", "upc", "Minecraft Launcher", "CurseForge", "Modrinth App", "Bloxstrap",
        "Code", "devenv", "rider64", "idea64", "WindowsTerminal", "cmd", "powershell", "pwsh", "conhost",
        "WINWORD", "EXCEL", "POWERPNT", "OUTLOOK", "olk", "ONENOTE", "Acrobat", "Notepad", "mspaint", "Photos",
        "obs64", "vlc", "mpc-hc64", "PotPlayerMini64", "Microsoft.Media.Player", "wallpaper32", "wallpaper64",
        "blender", "gimp-3.2", "RobloxStudioBeta", "NVIDIA app", "MSI.CentralServer", "AIDA64",
    };

    public static bool IsGame(string processName, (double Fps, double Ms)? frames) =>
        frames is { Fps: >= MinFps } && !NotGames.Contains(processName);
}
