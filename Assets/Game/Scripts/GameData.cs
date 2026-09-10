using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TumbleCircuit
{
    public enum MatchPhase { Home, Countdown, Playing, RoundResults, Podium }
    public enum CourseKind { Race, Survival, Collection }
    public enum PlayMode { Knockout, Practice, GrandPrix, Teams, Endless }

    [Serializable]
    public sealed class ProfileData
    {
        public int version = 1;
        public int endlessBestTicks;
        public string playerName = "Rookie";
        public int experience;
        public int bolts;
        public int wins;
        public int matches;
        public int jumps;
        public int finishes;
        public int selectedPaint;
        public int paintMask = 1;
        public float sound = .7f;
        // Music and effects are adjusted separately; -1 means "follow the legacy
        // master value", so an existing saved profile keeps behaving as it did.
        public float musicVolume = -1;
        public float effectVolume = -1;
        public bool reducedMotion;
        // GraphicsTier value. 0 is Auto and is written to disk like any other choice, so a
        // player who deliberately returns to Auto is stored the same way as one who never left it.
        public int graphicsQuality = (int)GraphicsTier.Auto;
        public string dailyDate = "";
        public int dailyFinishes;
        public bool dailyClaimed;
        public GraphicsTier GraphicsTier { get => GraphicsQuality.Clamp(graphicsQuality); set => graphicsQuality = (int)value; }
        public int Level => 1 + experience / 250;
        public bool OwnsPaint(int index) => index >= 0 && index < 6 && (paintMask & (1 << index)) != 0;
        public bool BuyPaint(int index)
        {
            if (index < 0 || index >= 6 || OwnsPaint(index) || bolts < 150) return false;
            bolts -= 150; paintMask |= 1 << index; return true;
        }
        public void RefreshDaily(string utcDate)
        {
            if (dailyDate == utcDate) return;
            dailyDate = utcDate; dailyFinishes = 0; dailyClaimed = false;
        }
        public bool ClaimDaily()
        {
            if (dailyClaimed || dailyFinishes < 3) return false;
            dailyClaimed = true; bolts += 100; return true;
        }
    }

    public static class ProfileStore
    {
        public static string SavePath => Path.Combine(Application.persistentDataPath, "courier-profile.json");
        public static ProfileData Load()
        {
            var p = new ProfileData();
            try
            {
                if (File.Exists(SavePath)) p = JsonUtility.FromJson<ProfileData>(File.ReadAllText(SavePath)) ?? p;
                p.experience = Math.Max(0, p.experience); p.bolts = Math.Max(0, p.bolts); p.paintMask |= 1;
                if (!p.OwnsPaint(p.selectedPaint)) p.selectedPaint = 0;
                p.sound = Mathf.Clamp01(p.sound); p.graphicsQuality = (int)GraphicsQuality.Clamp(p.graphicsQuality);
            }
            catch (Exception e) { Debug.LogWarning("Profile could not be read; starting a fresh session. " + e.GetType().Name); }
            p.RefreshDaily(DateTime.UtcNow.ToString("yyyy-MM-dd"));
            return p;
        }
        public static bool Save(ProfileData profile)
        {
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(profile, true));
                if (File.Exists(SavePath)) File.Copy(SavePath, SavePath + ".bak", true);
                File.Copy(tmp, SavePath, true); File.Delete(tmp);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("Progress could not be saved: " + e.GetType().Name); return false; }
        }
    }

    public sealed class RoundStandings
    {
        readonly HashSet<int> eligible;
        readonly HashSet<int> finished = new HashSet<int>();
        readonly HashSet<int> eliminated = new HashSet<int>();
        public readonly List<int> FinishOrder = new List<int>();
        public readonly int Capacity;
        public RoundStandings(IEnumerable<int> entrants, int capacity)
        {
            eligible = new HashSet<int>(entrants);
            Capacity = Math.Max(1, Math.Min(capacity, eligible.Count));
        }
        public bool Qualify(int id)
        {
            if (!eligible.Contains(id) || eliminated.Contains(id) || finished.Contains(id) || FinishOrder.Count >= Capacity) return false;
            finished.Add(id); FinishOrder.Add(id); return true;
        }
        public bool Eliminate(int id)
        {
            if (!eligible.Contains(id) || finished.Contains(id)) return false;
            return eliminated.Add(id);
        }
        public bool Revive(int id)=>eligible.Contains(id)&&!finished.Contains(id)&&eliminated.Remove(id);
        public void ResetResults() { finished.Clear(); eliminated.Clear(); FinishOrder.Clear(); }
        public bool IsQualified(int id) => finished.Contains(id);
        public bool IsEliminated(int id) => eliminated.Contains(id);
        public int ActiveCount => eligible.Count - eliminated.Count - finished.Count;
    }

    [Serializable]
    public sealed class CourseInfo
    {
        public string Name, Subtitle;
        public CourseKind Kind;
        public int MaxPlayers;
        public Color Color;
        public CourseInfo(string name, string subtitle, CourseKind kind, Color color, int maxPlayers)
        { Name = name; Subtitle = subtitle; Kind = kind; Color = color; MaxPlayers = maxPlayers; }
    }

    public static class GameCatalog
    {
        public static readonly string[] PaintIds = { "paint_tangerine", "paint_seaglass", "paint_lilac", "paint_solar", "paint_bubblegum", "paint_moondust" };
        public static readonly Color Ink = Hex("343552"), Mint = Hex("8DDCC2"), Orange = Hex("FFB181"), Cream = Hex("FFF5E7");
        public static readonly Color[] Paints = { Orange, Mint, Hex("B49AFF"), Hex("F9D65C"), Hex("F17CA8"), Hex("DAE5F1") };
        public static readonly string[] PaintNames = { "TANGERINE", "SEA GLASS", "LILAC", "SOLAR", "BUBBLEGUM", "MOON DUST" };
        public static readonly CourseInfo[] Courses = {
            new CourseInfo("SKYPORT SCRAMBLE", "Dodge the sweepers. Catch your flight.", CourseKind.Race, Hex("6FE4CE"), 32),
            new CourseInfo("PUNCHLINE PIER", "Time the gates. Take the outside line.", CourseKind.Race, Hex("B49AFF"), 24),
            new CourseInfo("TURBO TRANSIT", "Charge lanes and a leap of faith.", CourseKind.Race, Hex("FF8752"), 32),
            new CourseInfo("ORBITAL SWEEP", "Keep your feet. The floor is shrinking.", CourseKind.Survival, Hex("F9D65C"), 12),
            new CourseInfo("PARCEL PANIC", "Dodge, jump, and dive through cracked blocks.", CourseKind.Survival, Hex("F17CA8"), 16),
            new CourseInfo("CLOUD HOP", "Floating islands. Commit to the jump.", CourseKind.Race, Hex("8AC9FF"), 16),
            new CourseInfo("PETAL RUSH", "Moving walls, crumbling bridges, and ribbon lasers.", CourseKind.Race, Hex("B8DF8A"), 24),
            new CourseInfo("BLOOM HUNT", "Gather blooms. Chase bonuses. Top scores qualify.", CourseKind.Collection, Hex("F590B9"), 12),
            new CourseInfo("BLOOM BATTLE", "Gather charge. Send attacks. Keep your team alive.", CourseKind.Survival, Hex("79D9CE"), 8),
            new CourseInfo("PRISM POND", "Jump ribbons. Find openings. Clear the pulse rings.", CourseKind.Survival, Hex("BCA4EA"), 12),
            new CourseInfo("PETAL PLUNGE", "Tiles crumble underfoot. Keep a path to the next layer.", CourseKind.Survival, Hex("E7A9C7"), 16),
            new CourseInfo("TILT TOP GARDEN", "Read the tipping bridges. Choose your crossing.", CourseKind.Race, Hex("E8B59D"), 16),
            new CourseInfo("SNOWBALL SUMMIT", "Steer on ice. Time the snowball crossings.", CourseKind.Race, Hex("A8DCF0"), 24),
            new CourseInfo("BLOSSOM BARRAGE", "Watch the landing marks. Escape the seed bursts.", CourseKind.Survival, Hex("E9B6D9"), 12)
        };
        // Courses 11-13 are released with netcode protocol 5. An older worker refuses a
        // protocol 5 client outright, so a client offering 14 maps can never reach a
        // server that only knows 11; the two halves ship as one build.
        public const int ReleasedCourses = 14;
        public static bool Released(int id) => id >= 0 && id < ReleasedCourses;
        // Knockout cuts the field before each next map. Other modes reserve enough
        // room for the whole roster (including teammates who can be revived).
        public static int PlaylistCapacity(string mode, System.Collections.Generic.IEnumerable<int> route)
        {
            int limit=32;bool first=true;
            foreach(int id in route) {
                if(id<0||id>=Courses.Length)throw new ArgumentOutOfRangeException(nameof(route));
                if(first||mode!="knockout")limit=Math.Min(limit,Courses[id].MaxPlayers);
                first=false;
            }
            if(first)throw new ArgumentException("A playlist needs a map",nameof(route));
            return limit;
        }
        public static int QualifierCapacity(int entrants,int nextCourse)=>Math.Max(1,Math.Min(entrants/2,Courses[nextCourse].MaxPlayers));
        public static Color Hex(string value) { ColorUtility.TryParseHtmlString("#" + value, out Color c); return c; }
    }
}
