using Triforge.Api;
using Triforge.Presentation.Ui;
using Microsoft.Xna.Framework;
namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    int highlighted, requested = -1, selectFrame, letterFrame;
    bool quickStart;
    Buttons lastTitle;
    readonly string[] fileLabels = new string[3];
    readonly bool[] available = new bool[3];
    Vector2 menuPoint, menuScale;
    void ReturnToTitle()
    {
        if (playing)
        {
            Save();
            lastTitle = previous;
        }
        quickStart = false;
        requested = -1;
        letterFrame = selectFrame = highlighted = 0;
        buttons.Clear();
        Leave();
        Game.Ui.Title.Show();
    }
    void ReadFiles()
    {
        for (int i = 0; i < 3; i++)
        {
            int n = i + 1;
            bool exists = Game.Ui.FileSelect.FileExists(n);
            available[i] = !exists || ctx.FileData.GetOf(n, "saule", 0) == 1;
            int day = ctx.FileData.GetOf(n, "jour", 1);
            int hp = ctx.FileData.GetOf(n, "braise", rules.Hearth);
            string text = ctx.FileData.GetOf(n, "bilan", 0) switch
            {
                1 => L($"Aube du jour {day + 1}   •   Foyer {hp}", $"Dawn of Day {day + 1}   •   Fire {hp}"),
                2 => L($"Feu éteint   •   Nuit {day}", $"Fire lost   •   Night {day}"),
                3 => L("Cinq nuits réussies", "Five nights survived"),
                4 => L("Le val est libre", "The valley is free"),
                _ => L($"Jour {day}   •   Foyer {hp}", $"Day {day}   •   Fire {hp}")
            };
            fileLabels[i] = $"{n}     " + (!available[i] ? L("Autre jeu   •   Emplacement protégé", "Other game   •   Protected slot") : !exists ? L("Nouvelle colonie", "New settlement") : text);
        }
    }
    void SelectFile(int i)
    {
        if (!available[i] || requested != -1 || letterFrame > 0)
            return;
        requested = highlighted = i;
        if (trace)
            Log($"Colonie choisie • emplacement {i + 1}");
    }
    void Direct(ModContext context)
    {
        // Le raccourci vise le premier emplacement d'un profil dédié. Dans le lanceur,
        // la sélection reste manuelle. Les fichiers du jeu sont toujours créés par Triforge.
        quickStart = Game.Launch.Get("TLS_DIRECT") == "1";
        Game.Ui.FileSelect.Replace(Files);
        Game.Events.FileSelect.Opened.Subscribe(_ =>
        {
            selectFrame = 0;
            buttons.Clear();
            if (letterFrame == 0)
            {
                requested = -1;
                highlighted = 0;
                ReadFiles();
            }
            Game.Mouse.ShowsPointer = !quickStart;
        });
        Game.Events.Game.FileStarted.Subscribe(_ =>
        {
            quickStart = false;
            highlighted = letterFrame = selectFrame = 0;
            requested = -1;
            buttons.Clear();
        });
        Game.Events.Game.Reset.Subscribe(_ =>
        {
            quickStart = false;
            letterFrame = selectFrame = 0;
            requested = -1;
        });
        int time = 0;
        Game.Events.Input.Read.Subscribe(e =>
        {
            if (playing)
                return;
            var pressed = e.Held & ~lastTitle;
            DetectDevice(pressed);
            lastTitle = e.Held;
            var m = Game.Mouse;
            switch (Game.World.Module)
            {
                case GameModule.Intro:
                    e.Held = Buttons.None;
                    if (!quickStart)
                    {
                        if (m.Left.IsPressed)
                            device = Device.Mouse;
                        Game.Mouse.ShowsPointer = true;
                        if (LanguageInput(pressed))
                            return;
                    }
                    if (quickStart ? ++time > 15 : (pressed & (Buttons.A | Buttons.Start | Buttons.B)) != 0 || m.Left.IsPressed)
                        Game.Ui.Title.ToFileSelect();
                    return;
                case GameModule.FileSelect:
                    e.Held = Buttons.None;
                    ++selectFrame;
                    if (selectFrame == 2 && letterFrame == 0)
                        ReadFiles();
                    if (quickStart && letterFrame == 0 && selectFrame >= 2)
                    {
                        if (available[0])
                            requested = 0;
                        else
                        {
                            quickStart = false;
                            Game.Mouse.ShowsPointer = true;
                        }
                    }
                    if (requested < 0)
                    {
                        if (m.IsOver)
                        {
                            int px = (int)MathF.Round(menuPoint.X + m.PictureX * menuScale.X);
                            int py = (int)MathF.Round(menuPoint.Y + m.PictureY * menuScale.Y);
                            if (mouseTracked && (px != oldX || py != oldY))
                                highlighted = Hover(px, py, highlighted);
                            oldX = px;
                            oldY = py;
                            mouseTracked = true;
                        }
                        if ((pressed & Buttons.B) != 0 || m.Right.IsPressed)
                        {
                            ReturnToTitle();
                            return;
                        }
                        if (LanguageInput(pressed))
                            return;
                        if ((pressed & Buttons.Up) != 0)
                            highlighted = (highlighted + 2) % 3;
                        if ((pressed & Buttons.Down) != 0)
                            highlighted = (highlighted + 1) % 3;
                        if ((pressed & (Buttons.Start | Buttons.A)) != 0)
                            SelectFile(highlighted);
                        if (m.Left.IsPressed && m.IsOver)
                        {
                            int x = (int)MathF.Round(menuPoint.X + m.PictureX * menuScale.X), y = (int)MathF.Round(menuPoint.Y + m.PictureY * menuScale.Y);
                            for (int i = 0; i < buttons.Count; i++)
                                if (buttons[i].box.Contains(x, y))
                                {
                                    buttons[i].run();
                                    break;
                                }
                        }
                    }
                    if (requested < 0 || selectFrame < 32 || selectFrame % 15 != 2)
                        return;
                    int nativeCursor = Game.Ui.FileSelect.Cursor;
                    if (nativeCursor == requested)
                    {
                        if (letterFrame == 0 && Game.Ui.FileSelect.FileExists(requested + 1) && context.FileData.GetOf(requested + 1, "saule", 0) != 1)
                        {
                            requested = -1;
                            quickStart = false;
                            ReadFiles();
                            return;
                        }
                        e.Held = Buttons.Start;
                    }
                    else
                        e.Held = nativeCursor < requested ? Buttons.Down : Buttons.Up;
                    return;
                case GameModule.NamePlayer:
                    if (requested < 0)
                        return;
                    letterFrame++;
                    e.Held = letterFrame == 75 ? Buttons.A : letterFrame >= 90 && letterFrame % 15 == 0 ? Buttons.Start : Buttons.None;
                    return;
            }
        });
    }
    void Files(UiPainter p)
    {
        Title(p);
        buttons.Clear();
        menuPoint = p.GamePoint(0, 0);
        menuScale = (p.GamePoint(256, 256) - menuPoint) / 256;
        int x = width / 2, y = height / 2 - 51;
        Frame(x - 305, y, 610, 258, Sun);
        Text(L("Les colonies du val", "Choose a settlement"), x, y + 18, 31, Sun, true);
        if (quickStart || requested >= 0 || letterFrame > 0)
        {
            Text(L("Ouverture du val…", "Entering the valley…"), x, y + 110, 26, Ivory, true);
            Text(L("Le feu attend ses gardiens", "Who will guard the fire?"), x, y + 157, 20, Sage, true);
        }
        else
        {
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                Button(x - 266, y + 63 + i * 55, 532, 47, fileLabels[i], highlighted == i, () => SelectFile(n), i);
            }
        }
        Flat(0, height - 74, width + 1, 76, new Color(13, 21, 43));
        string hint = device == Device.Mouse ? L("Cliquez sur une partie pour jouer", "Click a save slot to play")
            : L("Flèches / stick   •   ", "Arrows / stick   •   ") + ActionKey + L(" ou Start pour jouer", " or Start to play");
        Text(hint, x, height - 50, 23, Ivory, true);
        if (!quickStart && requested < 0)
            Button(24, height - 60, 178, 43, AttackKey + L("   Retour", "   Back"), false, ReturnToTitle);
    }
}
