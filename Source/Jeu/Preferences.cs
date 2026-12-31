using Microsoft.Xna.Framework;
using Triforge.Api;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    // These choices belong to the player, not to a colony or a replay.
    bool english, guidance, reducedMotion;
    int scoreVolume, natureVolume;
    Rectangle languageHit;
    string L(string fr, string en) => english ? en : fr;
    string ToggleLabel(bool active) => active ? L("Oui", "On") : L("Non", "Off");
    enum Option
    {
        Actions, Alerts, Language, Guidance, Motion, Music, Ambience
    }
    void ChangeOption(int index, int delta = 0)
    {
        // Confirm cycles through the levels. Lateral input stops at either end.
        int Level(int n) => delta == 0 ? (n + 1) % 4 : Math.Clamp(n + delta, 0, 3);
        bool Toggle(bool flag) => delta == 0 ? !flag : delta > 0;
        switch ((Option)index)
        {
            case Option.Actions:
                S.Effects = Level(S.Effects);
                Sound("bois", false);
                break;
            case Option.Alerts:
                S.Alarms = Level(S.Alarms);
                Sound("cloche", true);
                break;
            case Option.Language:
                if (delta == 0 || repeat == 1)
                    ChangeLanguage();
                break;
            case Option.Guidance:
                ctx.Settings.Set("guidance", guidance = Toggle(guidance));
                break;
            case Option.Motion:
                ctx.Settings.Set("reduceMotion", reducedMotion = Toggle(reducedMotion));
                break;
            case Option.Music:
                ctx.Settings.Set("music", scoreVolume = Level(scoreVolume));
                break;
            case Option.Ambience:
                ctx.Settings.Set("ambience", natureVolume = Level(natureVolume));
                break;
        }
    }
    void ReadPreferences()
    {
        var prefs = ctx.Settings;
        english = Game.Launch.Get("TLS_LANG") switch
        {
            "en" => true,
            "fr" => false,
            _ => prefs.Get("english", false)
        };
        guidance = prefs.Get("guidance", true);
        reducedMotion = prefs.Get("reduceMotion", false);
        scoreVolume = Math.Clamp(prefs.Get("music", 2), 0, 3);
        natureVolume = Math.Clamp(prefs.Get("ambience", 2), 0, 3);
        if (trace)
            Log($"Preferences {(english ? "EN" : "FR")} tips={guidance} reduce={reducedMotion} music={scoreVolume} ambience={natureVolume}");
    }
    void ChangeLanguage()
    {
        english = !english;
        ctx.Settings.Set("english", english);
        if (v != null)
        {
            v.English = english;
        }
        if (!playing && Game.World.Module == GameModule.FileSelect)
            ReadFiles();
        if (trace)
            Log(english ? "Language EN" : "Language FR");
    }
    void LanguageSwitch(int cx, int y)
    {
        languageHit = Rect(cx - 136, y, 272, 42);
        Frame(cx - 136, y, 272, 42, Faint);
        Flat(cx + (english ? 0 : -131), y + 5, 131, 32, Sea);
        Text("Français", cx - 66, y + 10, 21, english ? Faint : Sun, true);
        Text("English", cx + 66, y + 10, 21, english ? Sun : Faint, true);
        Text("<", cx - 154, y + 8, 23, Sun, true);
        Text(">", cx + 154, y + 8, 23, Sun, true);
    }
    bool LanguageInput(Buttons pressed)
    {
        bool switchKey = (pressed & (Buttons.Left | Buttons.Right)) != 0;
        var m = Game.Mouse;
        int x = (int)MathF.Round(menuPoint.X + m.PictureX * menuScale.X);
        int y = (int)MathF.Round(menuPoint.Y + m.PictureY * menuScale.Y);
        var hit = languageHit;
        hit.Inflate((int)MathF.Ceiling(32 * uiScale), 0);
        if (!switchKey && !(m.Left.IsPressed && m.IsOver && hit.Contains(x, y)))
            return false;
        if (switchKey || !languageHit.Contains(x, y) || (x >= languageHit.Center.X) != english)
            ChangeLanguage();
        return true;
    }
}
