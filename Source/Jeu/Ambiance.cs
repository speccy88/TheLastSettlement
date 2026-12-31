using Triforge.Api;
using TheLastSettlement.Colonie;
using static TheLastSettlement.Colonie.Plan;

namespace TheLastSettlement;

public sealed partial class TheLastSettlementMod
{
    // Leave about 3 dB for overlapping hits, alarm bells and music transitions.
    const float OutputGain = .70f;
    // The engine smooths pan and gain. Keep a loop alive while the hero is
    // nearby, even at the edge of earshot. Never reopen a file every frame.
    sealed class Stem
    {
        public string Name;
        public SoundLoop Voice;
        public float Level;
        public void Stop(double seconds)
        {
            Voice?.Stop(seconds);
            Voice = null;
            Name = null;
            Level = 0;
        }
    }
    readonly Stem music = new(), weather = new(), brook = new(), hearth = new();
    readonly HashSet<string> silent = [];
    bool audioOff;
    int duck;
    int lastScore = -1;
    bool bigRaid;
    void Silence()
    {
        music.Stop(.4);
        weather.Stop(.4);
        brook.Stop(.4);
        hearth.Stop(.4);
        lastScore = -1;
        duck = 0;
    }
    void Mix(Stem layer, string name, float target, float pan = 0, bool stop = false)
    {
        if (layer.Name != name || stop)
            layer.Stop(stop ? .2 : 1.4);
        if (stop || name == null || silent.Contains(name))
            return;
        if (layer.Voice == null)
        {
            if (target < .003f)
                return;
            var sound = Game.Sound.PlayLoop(ctx, "Content/sons/" + name + ".ogg", volume: 0);
            if (sound == null)
            {
                silent.Add(name);
                Log("Boucle indisponible • " + name);
                return;
            }
            layer.Name = name;
            layer.Voice = sound;
            if (trace)
                Log($"Boucle {name} • {sound.IsPlaying}");
        }
        layer.Level += (target - layer.Level) * (layer == music ? .029f : .065f);
        layer.Voice.Volume = layer.Level * OutputGain;
        layer.Voice.Pan = Math.Clamp(pan, -.78f, .78f);
    }
    void Soundscape()
    {
        if (audioOff)
            return;
        if (!playing)
        {
            if (!quickStart && Game.World.Module is GameModule.Intro or GameModule.FileSelect or GameModule.NamePlayer)
            {
                Mix(music, "saule", scoreVolume * .15f, stop: scoreVolume == 0);
                Mix(weather, "bosquet", natureVolume * .10f, stop: natureVolume == 0);
            }
            return;
        }
        if (lastScore != S.Day)
        {
            lastScore = S.Day;
            bigRaid = S.Day == 30 || S.Waves.Any(g => g.Roles.Contains(Role.Chief));
        }
        bool night = v.Phase == Phase.Night;
        bool win = S.Result is Result.Morning or Result.Five or Result.Won;
        bool cave = H.Room is Place.Mine or Place.Source or Place.Vault;
        bool outdoors = H.Room == Place.Valley;
        bool attack = !win && (night || v.NightTick >= -8 * Hz || H.Room == Place.Source);
        float musicGain = scoreVolume * .205f * (Frozen ? .66f : 1);
        float ambience = natureVolume * .185f;
        if (S.Result == Result.Lost || H.Down > 0)
            musicGain *= .19f;
        else if (cave && !attack)
            musicGain *= .36f;
        if (duck > 0)
        {
            musicGain *= .55f;
            --duck;
        }
        Mix(music, attack ? (bigRaid ? "siege" : "remparts") : "saule", musicGain, stop: scoreVolume == 0);
        bool quiet = natureVolume == 0;
        Mix(weather, cave ? "grotte" : (night && !win || v.Phase == Phase.Dusk) ? "veille" : "bosquet",
            ambience * (cave ? 1.06f : outdoors ? .76f : .22f), stop: quiet);
        int stream = (Bank(Y(H.Tile)) + 2) * 16 - H.X;
        float wet = Math.Clamp((148 - Math.Abs(stream)) / 116f, 0, 1);
        Mix(brook, "rive", outdoors ? ambience * wet : 0, stream / 118f, quiet || !outdoors || Math.Abs(stream) > 185);
        int dx = Px(Fire) - H.X;
        float warmth = Math.Clamp(1.12f - MathF.Sqrt(Sq(dx, Py(Fire) - H.Y)) / 109f, 0, 1);
        Mix(hearth, "braises", ambience * (outdoors ? warmth : .45f), outdoors ? dx / 105f : 0,
            quiet || cave || v.Hearth.Hp <= 0 || outdoors && Valley.Dist(H, Fire) > 159 * 159);
    }
}
