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
                2 => "Le feu s’est éteint",
                3 => "Cinq nuits réussies",
                4 => "Le val est libre",
                _ => $"Jour {day}   •   Foyer {hp}"
            };
            fileLabels[i] = $"{n}     " + (!available[i] ? "Autre jeu   •   Emplacement protégé" : !exists ? "Nouvelle colonie" : text);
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
            lastTitle = e.Held;
            var m = Game.Mouse;
            switch (Game.World.Module)
            {
                case GameModule.Intro:
                    e.Held = Buttons.None;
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
                        if ((pressed & (Buttons.Up | Buttons.Left)) != 0)
                            highlighted = (highlighted + 2) % 3;
                        if ((pressed & (Buttons.Down | Buttons.Right)) != 0)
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
        Text("Les colonies du val", x, y + 18, 31, Sun, true);
        if (quickStart || requested >= 0 || letterFrame > 0)
        {
            Text("Ouverture du val…", x, y + 110, 26, Ivory, true);
            Text("Le feu attend ses gardiens", x, y + 157, 20, Sage, true);
        }
        else
        {
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                Button(x - 266, y + 63 + i * 55, 532, 47, fileLabels[i], highlighted == i, () => SelectFile(n));
            }
        }
        Flat(0, height - 74, width + 1, 76, new Color(13, 21, 43));
        Text("Flèches / stick   •   " + ActionKey + " ou Start pour jouer", x, height - 50, 23, Ivory, true);
    }
}
