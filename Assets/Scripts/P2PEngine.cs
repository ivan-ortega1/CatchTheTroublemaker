using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CatchTheTroublemaker
{
    /// <summary>
    /// Gameplay constants mirrored from server/config.js. Keeping them here means the
    /// peer-to-peer mode plays exactly like the server mode without needing a server.
    /// </summary>
    public static class P2PConfig
    {
        public const int Cols = 44;
        public const int Rows = 30;
        public const int Obstacles = 27;

        public const int CoinGoal = 50;
        public const int InitialCoins = 132;
        public const int MaxCoins = 140;
        public const int CoinRespawnMs = 1400;
        public const int GameDurationMs = 6 * 60 * 1000;
        public const int TickMs = 50;

        public const float PlayerRadius = 0.36f;
        public const float CoinPickupRadius = 0.52f;
        public const float CatchRadius = 0.95f;

        public const int LivesPerTroublemaker = 3;
        public const int RespawnMs = 3000;
        public const int GraceMs = 1500;
        public const int StartGraceMs = 5000;

        public const float SpeedParents = 5f;
        public const float SpeedTroublemakers = 6.3f;
        public const float SprintMultiplierParents = 1.55f;
        public const float SprintMultiplierTroublemakers = 1.6f;
        public const int SprintDurationMs = 1400;
        public const int SprintCooldownMs = 7000;
        public const int ConfiscateCooldownMs = 900;

        // Mirrors CONFIG.freezeRay in server/config.js.
        public const int FreezeRayFirstSpawnMinMs = 8000;
        public const int FreezeRayFirstSpawnMaxMs = 14000;
        public const int FreezeRayRespawnMinMs = 12000;
        public const int FreezeRayRespawnMaxMs = 22000;
        public const float FreezeRayPickupRadius = 0.65f;
        public const float FreezeRayLength = 7.5f;
        public const float FreezeRayHitRadius = 0.55f;
        public const float FreezeRayWallStep = 0.12f;
        public const int FreezeRayFreezeMs = 3000;
        public const float FreezeRayBotSeekRadius = 6f;
        public const float FreezeRayBotUseRange = 4.5f;

        // Mirrors CONFIG.happyMeal in server/config.js.
        public const int HappyMealMaxItems = 2;
        public const int HappyMealFirstSpawnMinMs = 8000;
        public const int HappyMealFirstSpawnMaxMs = 14000;
        public const int HappyMealRespawnMinMs = 12000;
        public const int HappyMealRespawnMaxMs = 22000;
        public const float HappyMealPickupRadius = 0.65f;
        public const int HappyMealLivesGain = 1;
        public const float HappyMealSpeedMultiplier = 1.35f;
        public const int HappyMealBoostMs = 5000;
        public const float HappyMealVenenousChance = 0.25f;
        public const int HappyMealVenenousLivesLoss = 1;
        public const float HappyMealVenenousSpeedMultiplier = 0.8f;
        public const float HappyMealBotSeekRadius = 6f;

        // Random match events (deterministic).
        public const int EventMinMs = 35000;
        public const int EventMaxMs = 70000;
        public const int EventDurationMs = 60000;
        public const float EarthquakeSpeedMultiplier = 0.55f;
        public const float ChuckySpeed = 3.2f;
        public const float ChuckyKillRadius = 0.85f;
        public const int MaxEvents = 24;

        public static string[] RoleOrder => CTTConfig.RoleOrder;

        public static string FamilyOf(string role) =>
            role != null && role.EndsWith("A", StringComparison.Ordinal) ? "A" : "B";

        public static string TeamOf(string role) =>
            role != null && role.StartsWith("troublemaker", StringComparison.Ordinal)
                ? "troublemakers" : "parents";

        public static string BotName(string role) => "BOT " + CTTConfig.RoleName(role, "en");

        public static Vector2 SpawnFor(string role)
        {
            switch (role)
            {
                case "fatherA": return new Vector2(3.5f, 3.5f);
                case "motherA": return new Vector2(6.5f, 3.5f);
                case "troublemakerA": return new Vector2(3.5f, Rows - 3.5f);
                case "fatherB": return new Vector2(Cols - 3.5f, Rows - 3.5f);
                case "motherB": return new Vector2(Cols - 6.5f, Rows - 3.5f);
                default: return new Vector2(Cols - 3.5f, 3.5f); // troublemakerB
            }
        }
    }

    /// <summary>One human participant in a peer-to-peer match.</summary>
    [Serializable]
    public class P2PHuman
    {
        public string id;
        public string name;
        public string role;
    }

    /// <summary>
    /// Deterministic lockstep match. Every peer constructs this with the same seed and
    /// the same ordered player list, feeds it the same per-tick inputs, and therefore
    /// reaches the same positions, the same winner and the same result Ã¢â‚¬â€ with no server.
    /// This is a direct C# port of server/engine.js.
    /// </summary>
    public class P2PMatch
    {
        private sealed class Map
        {
            public int cols, rows;
            public int[] tiles;
            public int[] reachable;
            public string theme;
        }

        private sealed class Player
        {
            public string id, name, role, family, team, color, shape;
            public bool isBot;
            public float x, y;
            public float lastX, lastY;
            public float intentX, intentY;
            public bool sprintHeld;
            public long sprintUntil, sprintReadyAt;
            public int coins, lives;
            public bool eliminated;
            public long respawnAt, graceUntil, nextConfiscateAt, nextThink;
            public long frozenUntil;
            public long boostUntil;
            public long slowUntil;
            public float facingX, facingY;
            public bool hasFreezeRay, useHeld;
            public bool connected = true;
        }

        private sealed class Coin
        {
            public int id;
            public float x, y;
            public long activeAt, spawnAt;
        }

        private sealed class HappyMeal
        {
            public int slot;
            public float x, y;
            public bool venenous;
        }

        private sealed class MatchResult
        {
            public string winnerTeam, winnerId, winnerName, dialogueId, dialogueRole, reason;
            public long durationMs, finishedAt;
            public int goal;
            public CTTStats stats;
            public CTTStanding[] standings;
        }

        private static readonly int[,] Directions = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };

        private readonly Map map;
        private readonly Dictionary<string, Vector2> spawns = new Dictionary<string, Vector2>();
        private readonly List<Player> players = new List<Player>();
        private readonly List<Coin> coins = new List<Coin>();
        private readonly List<HappyMeal> happyMeals = new List<HappyMeal>();
        private readonly long[] nextHappyMealAt = new long[P2PConfig.HappyMealMaxItems];
        private readonly Vector2?[] lastHappyMealAt = new Vector2?[P2PConfig.HappyMealMaxItems];
        private readonly List<long> respawns = new List<long>();
        private readonly List<int> spawnable = new List<int>();
        private readonly List<string> events = new List<string>();
        private uint rng;
        private uint itemRng;
        private uint venomRng;
        private uint eventRng;
        private CTTFreezeRay freezeRay;
        private long nextFreezeRayAt;
        private int nextCoinId = 1;
        private string status = "playing";
        private long startedAt, endsAt;
        private long tickCount;
        private string lastCatcherId;
        private string lastCaughtId;
        private CTTStats stats = new CTTStats();
        private MatchResult result;

        // Random temporary events.
        private string activeEventType; // null | earthquake | chucky
        private long activeEventUntil;
        private long nextEventAt;
        private float chuckyX, chuckyY;
        private float chuckyIntentX, chuckyIntentY;
        private long chuckyNextThink;

        public string Status => status;
        public bool Finished => result != null;
        public long TickCount => tickCount;
        public CTTResult CttResult => result == null ? null : new CTTResult
        {
            winnerTeam = result.winnerTeam,
            winnerId = result.winnerId,
            winnerName = result.winnerName,
            dialogueId = result.dialogueId,
            dialogueRole = result.dialogueRole,
            reason = result.reason,
            durationMs = result.durationMs,
            goal = result.goal,
            stats = result.stats,
            standings = result.standings,
            finishedAt = result.finishedAt,
        };

        public P2PMatch(uint seed, IList<P2PHuman> humans, long now = 0)
        {
            map = GenerateMap(seed);
            BuildSpawns(seed);
            rng = seed ^ 0x9e3779b9u;
            itemRng = seed ^ 0x51f0e7a3u;
            venomRng = seed ^ 0x2f4d7b19u;
            eventRng = seed ^ 0xA53C91D7u;
            ScheduleFreezeRay(now, true);
            for (int slot = 0; slot < P2PConfig.HappyMealMaxItems; slot++)
                ScheduleHappyMeal(now, true, slot);
            ScheduleNextEvent(now);

            foreach (P2PHuman human in humans) players.Add(MakePlayer(human));
            foreach (string role in P2PConfig.RoleOrder)
            {
                bool taken = false;
                foreach (Player p in players) if (p.role == role) { taken = true; break; }
                if (!taken) players.Add(MakePlayer(new P2PHuman
                {
                    id = "bot-" + role, name = P2PConfig.BotName(role), role = role,
                }));
            }

            // Head start: troublemakers cannot be caught for the first few seconds.
            foreach (Player p in players)
                if (p.team == "troublemakers") p.graceUntil = now + P2PConfig.StartGraceMs;

            for (int i = 0; i < map.tiles.Length; i++)
            {
                if (map.tiles[i] == 1 || map.reachable[i] != 1) continue;
                int c = i % map.cols;
                int r = i / map.cols;
                bool nearSpawn = false;
                foreach (string role in P2PConfig.RoleOrder)
                {
                    Vector2 s = SpawnOf(role);
                    if (Mathf.Abs(s.x - (c + 0.5f)) < 1.5f && Mathf.Abs(s.y - (r + 0.5f)) < 1.5f)
                    { nearSpawn = true; break; }
                }
                if (!nearSpawn) spawnable.Add(i);
            }
            for (int i = 0; i < P2PConfig.InitialCoins; i++) SpawnCoin(now);

            status = "playing";
            startedAt = now;
            endsAt = now + P2PConfig.GameDurationMs;
        }

        private Player MakePlayer(P2PHuman human)
        {
            Vector2 spawn = SpawnOf(human.role);
            string team = P2PConfig.TeamOf(human.role);
            float faceX = P2PConfig.Cols * 0.5f - spawn.x;
            float faceY = P2PConfig.Rows * 0.5f - spawn.y;
            float faceLen = Mathf.Sqrt(faceX * faceX + faceY * faceY);
            if (faceLen < 0.001f) { faceX = 1f; faceY = 0f; faceLen = 1f; }
            return new Player
            {
                id = human.id,
                name = string.IsNullOrEmpty(human.name) ? "Player" : human.name.Substring(0, Mathf.Min(24, human.name.Length)),
                role = human.role,
                family = P2PConfig.FamilyOf(human.role),
                team = team,
                color = CTTConfig.ColorOf(human.role, false).ToString(),
                shape = "square",
                isBot = human.id != null && human.id.StartsWith("bot-", StringComparison.Ordinal),
                x = spawn.x, y = spawn.y,
                lastX = spawn.x, lastY = spawn.y,
                facingX = faceX / faceLen,
                facingY = faceY / faceLen,
                lives = team == "troublemakers" ? P2PConfig.LivesPerTroublemaker : 0,
                connected = !(human.id != null && human.id.StartsWith("bot-", StringComparison.Ordinal)),
            };
        }

        /* ----------------------------- deterministic primitives ----------------------------- */

        // mulberry32 returns a double in [0,1). Implemented explicitly to avoid
        // float rounding differences between clients.
        private double Rand()
        {
            unchecked
            {
                rng += 0x6d2b79f5u;
                uint t = rng;
                t = (t ^ (t >> 15)) * (1u | t);
                t ^= t + ((t ^ (t >> 7)) * (61u | t));
                return ((t ^ (t >> 14)) & 0xffffffffu) / 4294967296.0;
            }
        }

        private static int Index(int c, int r, int cols) => r * cols + c;

        private static bool IsWall(Map m, int c, int r)
        {
            if (c < 0 || r < 0 || c >= m.cols || r >= m.rows) return true;
            return m.tiles[Index(c, r, m.cols)] == 1;
        }
        private double RandEvent()
        {
            unchecked
            {
                eventRng += 0x6d2b79f5u;
                uint t = eventRng;
                t = (t ^ (t >> 15)) * (1u | t);
                t ^= t + ((t ^ (t >> 7)) * (61u | t));
                return ((t ^ (t >> 14)) & 0xffffffffu) / 4294967296.0;
            }
        }

        private void ScheduleNextEvent(long now)
        {
            nextEventAt = now + P2PConfig.EventMinMs
                + (long)(RandEvent() * (P2PConfig.EventMaxMs - P2PConfig.EventMinMs));
        }

        private bool IsEventActive(string type, long now) => activeEventType == type && now < activeEventUntil;

        private void StartRandomEvent(long now)
        {
            activeEventType = RandEvent() < 0.5 ? "earthquake" : "chucky";
            activeEventUntil = now + P2PConfig.EventDurationMs;
            if (activeEventType == "chucky") SpawnChucky(now);
            events.Add("eventStart|" + activeEventType + "|" + activeEventUntil + "|" + now);
        }

        private void SpawnChucky(long now)
        {
            int chosen = -1;
            for (int attempt = 0; attempt < 30; attempt++)
            {
                if (spawnable.Count == 0) break;
                int idx = spawnable[(int)(RandEvent() * spawnable.Count)];
                float x = (idx % map.cols) + 0.5f;
                float y = (idx / map.cols) + 0.5f;
                bool near = false;
                foreach (Player p in players)
                {
                    if (p.eliminated) continue;
                    if (Dist(p.x, p.y, x, y) < 6f) { near = true; break; }
                }
                if (!near) { chosen = idx; break; }
                if (chosen < 0) chosen = idx;
            }
            if (chosen < 0)
            {
                Vector2 fallback = SpawnOf("motherB");
                chuckyX = fallback.x; chuckyY = fallback.y;
            }
            else
            {
                chuckyX = (chosen % map.cols) + 0.5f;
                chuckyY = (chosen / map.cols) + 0.5f;
            }
            chuckyIntentX = 0f; chuckyIntentY = 0f; chuckyNextThink = 0L;
        }

        private void EndActiveEvent(long now)
        {
            if (activeEventType == null) return;
            events.Add("eventEnd|" + activeEventType + "|" + now);
            activeEventType = null;
            activeEventUntil = 0L;
            chuckyIntentX = chuckyIntentY = 0f;
            ScheduleNextEvent(now);
        }

        private void UpdateActiveEvent(long now)
        {
            if (activeEventType != null)
            {
                if (now >= activeEventUntil) EndActiveEvent(now);
                return;
            }
            if (nextEventAt == 0) { ScheduleNextEvent(now); return; }
            if (now >= nextEventAt) StartRandomEvent(now);
        }

        private void ThinkChucky(long now)
        {
            if (activeEventType != "chucky") return;
            if (now < chuckyNextThink) return;
            chuckyNextThink = now + 250 + (int)(RandEvent() * 120);

            Player target = null;
            float best = float.PositiveInfinity;
            foreach (Player p in players)
            {
                if (p.eliminated || now < p.respawnAt) continue;
                float d = Dist(chuckyX, chuckyY, p.x, p.y);
                if (d < best) { best = d; target = p; }
            }
            if (target == null) { chuckyIntentX = chuckyIntentY = 0f; return; }
            Player proxy = new Player { x = chuckyX, y = chuckyY };
            Vector2 step = FirstStep(proxy, target);
            chuckyIntentX = step.x;
            chuckyIntentY = step.y;
        }

        private void MoveChucky(float dt)
        {
            if (activeEventType != "chucky") return;
            float speed = P2PConfig.ChuckySpeed;
            float nx = chuckyX + chuckyIntentX * speed * dt;
            float ny = chuckyY + chuckyIntentY * speed * dt;
            const float r = 0.35f;
            if (CanStand(map, nx, ny, r)) { chuckyX = nx; chuckyY = ny; }
            else
            {
                if (CanStand(map, nx, chuckyY, r)) chuckyX = nx;
                if (CanStand(map, chuckyX, ny, r)) chuckyY = ny;
            }
            chuckyX = Mathf.Clamp(chuckyX, 1.5f, map.cols - 1.5f);
            chuckyY = Mathf.Clamp(chuckyY, 1.5f, map.rows - 1.5f);
        }

        private void KillByChucky(Player p, long now)
        {
            if (p == null || p.eliminated || now < p.respawnAt) return;
            if (p.team == "troublemakers")
            {
                int dropped = p.coins;
                p.coins = 0;
                p.lives = 0;
                p.eliminated = true;
                p.respawnAt = long.MaxValue / 4;
                p.intentX = p.intentY = 0f;
                p.frozenUntil = 0L; p.boostUntil = 0L; p.slowUntil = 0L;
                if (p.hasFreezeRay) { p.hasFreezeRay = false; p.useHeld = false; ScheduleFreezeRay(now); }
                for (int i = 0; i < dropped; i++) respawns.Add(now + 200 + i * 45);
                lastCaughtId = p.id;
                events.Add("chuckyKill|" + p.id + "|" + p.family + "|" + dropped + "|" + p.x + "|" + p.y + "|" + now);
            }
            else
            {
                p.eliminated = true;
                p.respawnAt = long.MaxValue / 4;
                p.intentX = p.intentY = 0f;
                p.sprintHeld = false; p.useHeld = false;
                p.frozenUntil = 0L; p.boostUntil = 0L; p.slowUntil = 0L;
                if (p.hasFreezeRay) { p.hasFreezeRay = false; ScheduleFreezeRay(now); }
                events.Add("chuckyKill|" + p.id + "|" + p.family + "|0|" + p.x + "|" + p.y + "|" + now);
            }
            CheckWin(now);
        }

        private void ResolveChuckyKills(long now)
        {
            if (activeEventType != "chucky" || result != null) return;
            foreach (Player p in players)
            {
                if (p.eliminated || now < p.respawnAt) continue;
                if (Dist(chuckyX, chuckyY, p.x, p.y) <= P2PConfig.ChuckyKillRadius)
                {
                    KillByChucky(p, now);
                    if (result != null) return;
                }
            }
        }

        private static int[] FloodFill(Map map, int startC, int startR)
        {
            var seen = new int[map.cols * map.rows];
            if (IsWall(map, startC, startR)) return seen;
            int start = Index(startC, startR, map.cols);
            var queue = new List<int> { start };
            seen[start] = 1;
            for (int head = 0; head < queue.Count; head++)
            {
                int cur = queue[head];
                int c = cur % map.cols;
                int r = cur / map.cols;
                for (int d = 0; d < 4; d++)
                {
                    int nc = c + Directions[d, 0];
                    int nr = r + Directions[d, 1];
                    if (IsWall(map, nc, nr)) continue;
                    int ni = Index(nc, nr, map.cols);
                    if (seen[ni] == 1) continue;
                    seen[ni] = 1;
                    queue.Add(ni);
                }
            }
            return seen;
        }

        private static readonly string[] MapThemes =
        {
            "urban", "rural", "park", "spring", "summer", "autumn", "winter",
        };

        private static string PickTheme(uint seed)
        {
            // Deterministic per match; same seed => same theme on all peers.
            uint mixed = unchecked(seed ^ 0xB5297A4Du);
            return MapThemes[(int)(mixed % (uint)MapThemes.Length)];
        }

        private static Map GenerateMap(uint seed)
        {
            var randSeed = seed;
            Func<double> rand = () => RandStatic(ref randSeed);
            var tiles = new int[P2PConfig.Cols * P2PConfig.Rows];

            for (int c = 0; c < P2PConfig.Cols; c++)
            {
                tiles[Index(c, 0, P2PConfig.Cols)] = 1;
                tiles[Index(c, P2PConfig.Rows - 1, P2PConfig.Cols)] = 1;
            }
            for (int r = 0; r < P2PConfig.Rows; r++)
            {
                tiles[Index(0, r, P2PConfig.Cols)] = 1;
                tiles[Index(P2PConfig.Cols - 1, r, P2PConfig.Cols)] = 1;
            }

            var zones = new List<Vector2Int>();
            foreach (string role in P2PConfig.RoleOrder)
            {
                Vector2 s = P2PConfig.SpawnFor(role);
                zones.Add(new Vector2Int(Mathf.FloorToInt(s.x), Mathf.FloorToInt(s.y)));
            }

            int placed = 0;
            int attempts = 0;
            while (placed < P2PConfig.Obstacles && attempts < P2PConfig.Obstacles * 20)
            {
                attempts++;
                int c = 2 + Mathf.FloorToInt((float)(rand() * (P2PConfig.Cols - 5)));
                int r = 2 + Mathf.FloorToInt((float)(rand() * (P2PConfig.Rows - 5)));
                int w = 2 + Mathf.FloorToInt((float)(rand() * 3));
                int h = 1 + Mathf.FloorToInt((float)(rand() * 3));
                bool blocked = false;
                foreach (Vector2Int zone in zones)
                {
                    if (c <= zone.x + 4 && c + w >= zone.x - 1 && r <= zone.y + 4 && r + h >= zone.y - 1)
                    { blocked = true; break; }
                }
                if (blocked) continue;
                for (int rr = r; rr < r + h && rr < P2PConfig.Rows - 1; rr++)
                    for (int cc = c; cc < c + w && cc < P2PConfig.Cols - 1; cc++)
                        tiles[Index(cc, rr, P2PConfig.Cols)] = 1;
                placed++;
            }

            var map = new Map
            {
                cols = P2PConfig.Cols,
                rows = P2PConfig.Rows,
                tiles = tiles,
                theme = PickTheme(seed),
            };
            Vector2 start = P2PConfig.SpawnFor("fatherA");
            map.reachable = FloodFill(map, Mathf.FloorToInt(start.x), Mathf.FloorToInt(start.y));
            return map;
        }

        /// <summary>
        /// Pick one distinct, well-separated spawn for every role. The choice is
        /// seeded from the match seed, so every peer rebuilds the same points, while
        /// a new match shuffles the cast around the map. Mirrors buildSpawns() in
        /// server/engine.js, which keeps browser and Unity layouts in parity.
        /// </summary>
        private void BuildSpawns(uint seed)
        {
            var randSeed = seed ^ 0xa53c9e17u;
            Func<double> rand = () => RandStatic(ref randSeed);
            var candidates = new List<int>();
            for (int r = 2; r < map.rows - 2; r++)
            {
                for (int c = 2; c < map.cols - 2; c++)
                {
                    int idx = Index(c, r, map.cols);
                    if (map.tiles[idx] == 1 || map.reachable[idx] != 1) continue;
                    bool clear = true;
                    for (int dr = -1; dr <= 1 && clear; dr++)
                    {
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            if (IsWall(map, c + dc, r + dr)) { clear = false; break; }
                        }
                    }
                    if (clear) candidates.Add(idx);
                }
            }

            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int j = (int)(rand() * (i + 1));
                int swap = candidates[i];
                candidates[i] = candidates[j];
                candidates[j] = swap;
            }

            int[] separations = { 16, 14, 12, 10, 8, 6, 4, 2, 0 };
            var chosen = new List<Vector2>();
            foreach (int separation in separations)
            {
                chosen.Clear();
                foreach (int idx in candidates)
                {
                    float x = (idx % map.cols) + 0.5f;
                    float y = (idx / map.cols) + 0.5f;
                    bool ok = true;
                    foreach (Vector2 p in chosen)
                    {
                        float ddx = p.x - x;
                        float ddy = p.y - y;
                        if (Mathf.Sqrt(ddx * ddx + ddy * ddy) < separation) { ok = false; break; }
                    }
                    if (!ok) continue;
                    chosen.Add(new Vector2(x, y));
                    if (chosen.Count == P2PConfig.RoleOrder.Length) break;
                }
                if (chosen.Count == P2PConfig.RoleOrder.Length) break;
            }

            spawns.Clear();
            if (chosen.Count < P2PConfig.RoleOrder.Length)
            {
                foreach (string role in P2PConfig.RoleOrder)
                    spawns[role] = P2PConfig.SpawnFor(role);
                return;
            }
            AssignSpawns(chosen);
        }

        /// <summary>Squared distance in half-tile units, kept as an exact integer.</summary>
        private static long SqrDist2(Vector2 a, Vector2 b)
        {
            long dx = Mathf.RoundToInt((a.x - b.x) * 2f);
            long dy = Mathf.RoundToInt((a.y - b.y) * 2f);
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// Map the chosen points onto roles (0 fatherA, 1 motherA, 2 troublemakerA,
        /// 3 fatherB, 4 motherB, 5 troublemakerB). All 720 permutations are tested so
        /// each troublemaker starts as far as possible from its own parents; keeping a
        /// family's parents together only breaks ties.
        /// </summary>
        private void AssignSpawns(List<Vector2> points)
        {
            int n = points.Count;
            var perm = new int[n];
            for (int i = 0; i < n; i++) perm[i] = i;
            var best = (int[])perm.Clone();
            long bestScore = long.MinValue;

            while (true)
            {
                Vector2 fa = points[perm[0]], ma = points[perm[1]], ta = points[perm[2]];
                Vector2 fb = points[perm[3]], mb = points[perm[4]], tb = points[perm[5]];
                long nearA = Math.Min(SqrDist2(ta, fa), SqrDist2(ta, ma));
                long nearB = Math.Min(SqrDist2(tb, fb), SqrDist2(tb, mb));
                long parents = SqrDist2(fa, ma) + SqrDist2(fb, mb);
                long score = Math.Min(nearA, nearB) * 1000000000L
                    + (nearA + nearB) * 1000000L - parents;
                if (score > bestScore)
                {
                    bestScore = score;
                    Array.Copy(perm, best, n);
                }

                int k = n - 2;
                while (k >= 0 && perm[k] >= perm[k + 1]) k--;
                if (k < 0) break;
                int l = n - 1;
                while (perm[l] <= perm[k]) l--;
                int swap = perm[k];
                perm[k] = perm[l];
                perm[l] = swap;
                for (int a = k + 1, b = n - 1; a < b; a++, b--)
                {
                    swap = perm[a];
                    perm[a] = perm[b];
                    perm[b] = swap;
                }
            }

            for (int i = 0; i < n; i++)
                spawns[P2PConfig.RoleOrder[i]] = points[best[i]];
        }

        private Vector2 SpawnOf(string role)
        {
            Vector2 spawn;
            return role != null && spawns.TryGetValue(role, out spawn)
                ? spawn : P2PConfig.SpawnFor(role);
        }

        private static double RandStatic(ref uint state)
        {
            unchecked
            {
                state += 0x6d2b79f5u;
                uint t = state;
                t = (t ^ (t >> 15)) * (1u | t);
                t ^= t + ((t ^ (t >> 7)) * (61u | t));
                return ((t ^ (t >> 14)) & 0xffffffffu) / 4294967296.0;
            }
        }

        private Vector2 FirstStep(Player from, Player to)
        {
            int sc = Mathf.Clamp(Mathf.FloorToInt(from.x), 0, map.cols - 1);
            int sr = Mathf.Clamp(Mathf.FloorToInt(from.y), 0, map.rows - 1);
            int tc = Mathf.Clamp(Mathf.FloorToInt(to.x), 0, map.cols - 1);
            int tr = Mathf.Clamp(Mathf.FloorToInt(to.y), 0, map.rows - 1);
            int startIdx = Index(sc, sr, map.cols);
            int targetIdx = Index(tc, tr, map.cols);
            if (startIdx == targetIdx)
            {
                float ddx = to.x - from.x;
                float ddy = to.y - from.y;
                if (Mathf.Abs(ddx) < 0.001f && Mathf.Abs(ddy) < 0.001f) return Vector2.zero;
                return new Vector2(ddx, ddy);
            }
            if (IsWall(map, tc, tr)) return new Vector2(to.x - from.x, to.y - from.y);

            var prev = new int[map.cols * map.rows];
            for (int i = 0; i < prev.Length; i++) prev[i] = -1;
            var seen = new int[map.cols * map.rows];
            var queue = new List<int> { startIdx };
            seen[startIdx] = 1;
            int found = -1;
            for (int head = 0; head < queue.Count && found == -1; head++)
            {
                int cur = queue[head];
                int c = cur % map.cols;
                int r = cur / map.cols;
                for (int d = 0; d < 4; d++)
                {
                    int nc = c + Directions[d, 0];
                    int nr = r + Directions[d, 1];
                    if (IsWall(map, nc, nr)) continue;
                    int ni = Index(nc, nr, map.cols);
                    if (seen[ni] == 1) continue;
                    seen[ni] = 1;
                    prev[ni] = cur;
                    if (ni == targetIdx) { found = ni; break; }
                    queue.Add(ni);
                }
            }
            if (found == -1)
            {
                float ddx = to.x - from.x;
                float ddy = to.y - from.y;
                if (Mathf.Abs(ddx) < 0.001f && Mathf.Abs(ddy) < 0.001f) return Vector2.zero;
                return new Vector2(ddx, ddy);
            }
            int step = found;
            while (prev[step] != -1 && prev[step] != startIdx) step = prev[step];
            return new Vector2((step % map.cols) - sc, (step / map.cols) - sr);
        }

        private Vector2 FirstStepTo(Player from, Vector2 target)
        {
            var proxy = new Player { x = target.x, y = target.y };
            return FirstStep(from, proxy);
        }

        private Vector2 FleeTarget(Player from, Player threat)
        {
            Vector2 best = new Vector2(from.x, from.y);
            double bestScore = double.NegativeInfinity;
            for (int i = 0; i < 48; i++)
            {
                int idx = (int)(Rand() * map.tiles.Length);
                if (idx < 0 || idx >= map.tiles.Length) continue;
                if (map.tiles[idx] == 1 || map.reachable[idx] != 1) continue;
                float x = (idx % map.cols) + 0.5f;
                float y = (idx / map.cols) + 0.5f;
                float fromDist = Mathf.Sqrt((x - from.x) * (x - from.x) + (y - from.y) * (y - from.y));
                if (fromDist > 13f) continue;
                float threatDist = Mathf.Sqrt((x - threat.x) * (x - threat.x) + (y - threat.y) * (y - threat.y));
                float score = threatDist - fromDist * 0.12f;
                if (score > bestScore) { bestScore = score; best = new Vector2(x, y); }
            }
            return best;
        }

        private static bool CanStand(Map map, float x, float y, float radius)
        {
            return !IsWall(map, Mathf.FloorToInt(x - radius), Mathf.FloorToInt(y - radius))
                && !IsWall(map, Mathf.FloorToInt(x + radius), Mathf.FloorToInt(y - radius))
                && !IsWall(map, Mathf.FloorToInt(x - radius), Mathf.FloorToInt(y + radius))
                && !IsWall(map, Mathf.FloorToInt(x + radius), Mathf.FloorToInt(y + radius));
        }

        private void Move(Player p, float dx, float dy, float speed, float dt)
        {
            float length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length < 0.001f) return;
            dx /= length;
            dy /= length;
            float step = speed * (float)dt;
            float nx = p.x + dx * step;
            float ny = p.y + dy * step;
            bool movedX = false;
            bool movedY = false;

            if (CanStand(map, nx, p.y, P2PConfig.PlayerRadius)) { p.x = nx; movedX = true; }
            else movedY |= NudgeTowardTileCenterY(p, step);

            if (CanStand(map, p.x, ny, P2PConfig.PlayerRadius)) { p.y = ny; movedY = true; }
            else movedX |= NudgeTowardTileCenterX(p, step);

            // Corner/wall slide fallback: if blocked on the intended axis, try perpendiculars
            // so bots don't get pinned while pathing through tight turns.
            if (!movedX && !movedY)
            {
                if (Mathf.Abs(dx) >= Mathf.Abs(dy))
                {
                    if (CanStand(map, p.x, p.y + step, P2PConfig.PlayerRadius)) p.y += step;
                    else if (CanStand(map, p.x, p.y - step, P2PConfig.PlayerRadius)) p.y -= step;
                    else if (CanStand(map, p.x - Mathf.Sign(dx == 0 ? 1 : dx) * step, p.y, P2PConfig.PlayerRadius)) p.x -= Mathf.Sign(dx == 0 ? 1 : dx) * step;
                }
                else
                {
                    if (CanStand(map, p.x + step, p.y, P2PConfig.PlayerRadius)) p.x += step;
                    else if (CanStand(map, p.x - step, p.y, P2PConfig.PlayerRadius)) p.x -= step;
                    else if (CanStand(map, p.x, p.y - Mathf.Sign(dy == 0 ? 1 : dy) * step, P2PConfig.PlayerRadius)) p.y -= Mathf.Sign(dy == 0 ? 1 : dy) * step;
                }
            }
        }

        private bool NudgeTowardTileCenterX(Player p, float maxStep)
        {
            float center = Mathf.Floor(p.x) + 0.5f;
            float delta = center - p.x;
            if (Mathf.Abs(delta) < 0.01f) return false;
            float move = Mathf.Sign(delta) * Mathf.Min(maxStep, Mathf.Abs(delta));
            float nx = p.x + move;
            if (!CanStand(map, nx, p.y, P2PConfig.PlayerRadius)) return false;
            p.x = nx;
            return true;
        }

        private bool NudgeTowardTileCenterY(Player p, float maxStep)
        {
            float center = Mathf.Floor(p.y) + 0.5f;
            float delta = center - p.y;
            if (Mathf.Abs(delta) < 0.01f) return false;
            float move = Mathf.Sign(delta) * Mathf.Min(maxStep, Mathf.Abs(delta));
            float ny = p.y + move;
            if (!CanStand(map, p.x, ny, P2PConfig.PlayerRadius)) return false;
            p.y = ny;
            return true;
        }

        private static float Round2(float n) => Mathf.Round(n * 100f) / 100f;

        private static float Dist(float ax, float ay, float bx, float by) =>
            Mathf.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        private static bool RayClear(Map map, float x, float y, float dx, float dy, float limit)
        {
            for (float t = P2PConfig.FreezeRayWallStep; t <= limit; t += P2PConfig.FreezeRayWallStep)
                if (IsWall(map, Mathf.FloorToInt(x + dx * t), Mathf.FloorToInt(y + dy * t)))
                    return false;
            return true;
        }

        private void ScheduleFreezeRay(long now, bool first = false)
        {
            long min = first ? P2PConfig.FreezeRayFirstSpawnMinMs : P2PConfig.FreezeRayRespawnMinMs;
            long max = first ? P2PConfig.FreezeRayFirstSpawnMaxMs : P2PConfig.FreezeRayRespawnMaxMs;
            nextFreezeRayAt = now + min + (long)(RandStatic(ref itemRng) * (max - min));
        }

        private void SpawnFreezeRay(long now)
        {
            if (freezeRay != null || spawnable.Count == 0) return;
            int chosen = spawnable[(int)(RandStatic(ref itemRng) * spawnable.Count)];
            for (int attempt = 0; attempt < 10; attempt++)
            {
                int idx = spawnable[(int)(RandStatic(ref itemRng) * spawnable.Count)];
                float x = (idx % map.cols) + 0.5f;
                float y = (idx / map.cols) + 0.5f;
                bool occupied = false;
                foreach (Player p in players)
                {
                    if (p.eliminated || now < p.respawnAt) continue;
                    if (Dist(p.x, p.y, x, y) < 3f) { occupied = true; break; }
                }
                if (!occupied) { chosen = idx; break; }
            }
            freezeRay = new CTTFreezeRay
            {
                x = (chosen % map.cols) + 0.5f,
                y = (chosen / map.cols) + 0.5f,
            };
            events.Add("freezeRaySpawn||" + freezeRay.x + "|" + freezeRay.y + "|" + now);
        }

        private void PickupFreezeRay(Player player, long now)
        {
            if (freezeRay == null || player.hasFreezeRay) return;
            player.hasFreezeRay = true;
            events.Add("freezeRayPickup|" + player.id + "|" + player.x + "|" + player.y + "|" + now);
            freezeRay = null;
            ScheduleFreezeRay(now);
        }

        private void ScheduleHappyMeal(long now, bool first, int slot)
        {
            long min = first ? P2PConfig.HappyMealFirstSpawnMinMs : P2PConfig.HappyMealRespawnMinMs;
            long max = first ? P2PConfig.HappyMealFirstSpawnMaxMs : P2PConfig.HappyMealRespawnMaxMs;
            nextHappyMealAt[slot] = now + min + (long)(RandStatic(ref itemRng) * (max - min));
        }

        private static bool SameHappyMealPoint(Vector2? point, float x, float y)
        {
            return point.HasValue
                && Mathf.Abs(point.Value.x - x) < 0.01f
                && Mathf.Abs(point.Value.y - y) < 0.01f;
        }

        private void SpawnHappyMeal(long now, int slot)
        {
            foreach (HappyMeal m in happyMeals) if (m.slot == slot) return;
            if (spawnable.Count == 0) return;

            int chosen = -1;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                int idx = spawnable[(int)(RandStatic(ref itemRng) * spawnable.Count)];
                float x = (idx % map.cols) + 0.5f;
                float y = (idx / map.cols) + 0.5f;
                bool occupied = false;
                foreach (Player p in players)
                {
                    if (p.eliminated || now < p.respawnAt) continue;
                    if (Dist(p.x, p.y, x, y) < 3f) { occupied = true; break; }
                }

                bool duplicate = SameHappyMealPoint(lastHappyMealAt[slot], x, y);
                if (!duplicate && freezeRay != null && Dist(freezeRay.x, freezeRay.y, x, y) < 0.5f)
                    duplicate = true;
                if (!duplicate)
                {
                    foreach (HappyMeal m in happyMeals)
                    {
                        if (Dist(m.x, m.y, x, y) < 0.5f) { duplicate = true; break; }
                    }
                }
                if (!occupied && !duplicate) { chosen = idx; break; }
            }
            if (chosen < 0)
            {
                // Even when every candidate is near an actor, never farm the
                // tile that was just consumed if another spawnable tile exists.
                var alternatives = new List<int>();
                foreach (int idx in spawnable)
                {
                    float x = (idx % map.cols) + 0.5f;
                    float y = (idx / map.cols) + 0.5f;
                    bool usable = !SameHappyMealPoint(lastHappyMealAt[slot], x, y)
                                  && !(freezeRay != null && Dist(freezeRay.x, freezeRay.y, x, y) < 0.5f);
                    if (usable)
                    {
                        foreach (HappyMeal m in happyMeals)
                            if (Dist(m.x, m.y, x, y) < 0.5f) { usable = false; break; }
                    }
                    if (usable) alternatives.Add(idx);
                }
                var pool = alternatives.Count > 0 ? alternatives : spawnable;
                chosen = pool[(int)(RandStatic(ref itemRng) * pool.Count)];
            }

            var meal = new HappyMeal
            {
                slot = slot,
                x = (chosen % map.cols) + 0.5f,
                y = (chosen / map.cols) + 0.5f,
                // Separate RNG stream: the meal placement sequence must not change.
                venenous = RandStatic(ref venomRng) < P2PConfig.HappyMealVenenousChance,
            };
            happyMeals.Add(meal);
            events.Add("happyMealSpawn||" + meal.x + "|" + meal.y + "|" + now);
        }

        private void PickupHappyMeal(Player player, HappyMeal meal, long now)
        {
            int index = happyMeals.IndexOf(meal);
            if (index < 0 || player.team != "troublemakers" || player.eliminated
                || now < player.respawnAt || now < player.frozenUntil) return;
            happyMeals.RemoveAt(index);
            lastHappyMealAt[meal.slot] = new Vector2(meal.x, meal.y);

            bool venenous = meal.venenous;
            bool killed = false;
            int livesDelta;
            if (venenous)
            {
                livesDelta = -P2PConfig.HappyMealVenenousLivesLoss;
                player.lives += livesDelta;
                player.boostUntil = 0L;
                player.slowUntil = now + P2PConfig.HappyMealBoostMs;
                if (player.lives <= 0)
                {
                    // The last life behaves like a grounding: coins and a carried
                    // ray are lost, but no parent gets a catch credit or event.
                    player.lives = 0;
                    killed = true;
                    int dropped = player.coins;
                    player.coins = 0;
                    for (int i = 0; i < dropped; i++) respawns.Add(now + 200 + i * 45);
                    if (player.hasFreezeRay)
                    {
                        player.hasFreezeRay = false;
                        player.useHeld = false;
                        ScheduleFreezeRay(now);
                    }
                    player.eliminated = true;
                    player.intentX = player.intentY = 0f;
                    player.frozenUntil = 0L;
                    player.slowUntil = 0L;
                }
            }
            else
            {
                livesDelta = P2PConfig.HappyMealLivesGain;
                player.lives += livesDelta;
                player.boostUntil = now + P2PConfig.HappyMealBoostMs;
                player.slowUntil = 0L;
            }

            events.Add("happyMealPickup|" + player.id + "|" + meal.x + "|" + meal.y + "|"
                       + livesDelta + "|" + now + "|" + venenous + "|" + player.lives + "|" + killed);
            ScheduleHappyMeal(now, false, meal.slot);
        }

        private bool RayHitsTarget(Player shooter, Player target, float dx, float dy, long now)
        {
            if (target.id == shooter.id || target.team == shooter.team) return false;
            if (target.eliminated || now < target.respawnAt) return false;
            float vx = target.x - shooter.x;
            float vy = target.y - shooter.y;
            float along = vx * dx + vy * dy;
            if (along < 0f || along > P2PConfig.FreezeRayLength) return false;
            if (Mathf.Abs(vx * dy - vy * dx) > P2PConfig.FreezeRayHitRadius) return false;
            return RayClear(map, shooter.x, shooter.y, dx, dy, Mathf.Max(P2PConfig.FreezeRayWallStep, along));
        }

        private bool FireFreezeRay(Player shooter, long now, float aimX, float aimY)
        {
            if (!shooter.hasFreezeRay || shooter.eliminated || now < shooter.frozenUntil) return false;
            shooter.hasFreezeRay = false;
            float dx = aimX;
            float dy = aimY;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) { dx = shooter.facingX; dy = shooter.facingY; }
            else { dx /= len; dy /= len; }
            shooter.facingX = dx;
            shooter.facingY = dy;

            int hits = 0;
            foreach (Player target in players)
            {
                if (!RayHitsTarget(shooter, target, dx, dy, now)) continue;
                target.frozenUntil = Math.Max(target.frozenUntil, now + P2PConfig.FreezeRayFreezeMs);
                hits++;
                events.Add("freeze|" + target.id + "|" + target.x + "|" + target.y + "|"
                           + P2PConfig.FreezeRayFreezeMs + "|" + shooter.id + "|" + now);
            }
            events.Add("freezeRay|" + shooter.id + "|" + shooter.x + "|" + shooter.y + "|"
                       + Round2(dx) + "|" + Round2(dy) + "|" + hits + "|" + now);
            // Restart the full respawn window from the shot, not from the pickup.
            ScheduleFreezeRay(now);
            return true;
        }

        /// <summary>
        /// Bots save the item for their own family match-up: a parent wants the child
        /// it can catch, and a troublemaker wants the parent that can catch it.
        /// </summary>
        private void BotUseFreezeRay(Player bot, long now)
        {
            if (!bot.hasFreezeRay || bot.eliminated || now < bot.frozenUntil || now < bot.respawnAt) return;
            if (bot.team == "parents" && !ParentsActive(bot.family)) return;
            string wantedTeam = bot.team == "parents" ? "troublemakers" : "parents";
            Player best = null;
            float bestDist = float.PositiveInfinity;
            foreach (Player p in players)
            {
                if (p.team != wantedTeam || p.family != bot.family) continue;
                if (p.eliminated || now < p.respawnAt) continue;
                float dist = Dist(bot.x, bot.y, p.x, p.y);
                if (dist > P2PConfig.FreezeRayBotUseRange || dist >= bestDist) continue;
                float dx = (p.x - bot.x) / Mathf.Max(0.001f, dist);
                float dy = (p.y - bot.y) / Mathf.Max(0.001f, dist);
                if (!RayClear(map, bot.x, bot.y, dx, dy, dist)) continue;
                best = p;
                bestDist = dist;
            }
            if (best == null) return;
            FireFreezeRay(bot, now, best.x - bot.x, best.y - bot.y);
        }

        /* ----------------------------- commands ----------------------------- */

        public void SetInput(string id, float dx, float dy, bool sprint, bool use, long now)
        {
            Player p = Find(id);
            if (p == null || p.eliminated || now < p.respawnAt) return;
            if (p.team == "parents" && !ParentsActive(p.family))
            {
                p.intentX = p.intentY = 0f;
                p.sprintHeld = false;
                p.useHeld = false;
                return;
            }
            if (now < p.frozenUntil)
            {
                p.intentX = p.intentY = 0f;
                p.useHeld = use;
                p.sprintHeld = sprint;
                return;
            }
            p.intentX = Mathf.Clamp(dx, -1f, 1f);
            p.intentY = Mathf.Clamp(dy, -1f, 1f);
            float len = Mathf.Sqrt(p.intentX * p.intentX + p.intentY * p.intentY);
            if (len > 0.001f)
            {
                p.facingX = p.intentX / len;
                p.facingY = p.intentY / len;
            }
            if (sprint && !p.sprintHeld && now >= p.sprintReadyAt) TriggerSprint(p, now);
            p.sprintHeld = sprint;
            if (use && !p.useHeld) FireFreezeRay(p, now, p.facingX, p.facingY);
            p.useHeld = use;
        }

        /// <summary>
        /// A real player left the match (not the host). Their character dies/leaves
        /// immediately and win conditions are re-evaluated.
        /// </summary>
        public void HandlePlayerQuit(string id, long now)
        {
            Player p = Find(id);
            if (p == null || p.isBot || result != null) return;

            p.connected = false;
            p.intentX = 0f;
            p.intentY = 0f;
            p.sprintHeld = false;
            p.useHeld = false;
            bool hadRay = p.hasFreezeRay;
            p.hasFreezeRay = false;
            if (hadRay) ScheduleFreezeRay(now);

            if (p.team == "troublemakers")
            {
                // Quitting troublemaker dies immediately.
                if (!p.eliminated)
                {
                    int dropped = p.coins;
                    p.coins = 0;
                    p.lives = 0;
                    p.eliminated = true;
                    p.frozenUntil = 0L;
                    p.boostUntil = 0L;
                    p.slowUntil = 0L;
                    lastCaughtId = p.id;
                    for (int i = 0; i < dropped; i++) respawns.Add(now + 200 + i * 45);
                    events.Add("quit|" + p.id + "|" + p.family + "|" + dropped + "|" + p.x + "|" + p.y + "|" + now);
                }

                bool anyRealTroublemakerLeft = false;
                bool anyTroublemakerAlive = false;
                foreach (Player q in players)
                {
                    if (q.team != "troublemakers" || q.eliminated) continue;
                    anyTroublemakerAlive = true;
                    if (!q.isBot && q.connected) anyRealTroublemakerLeft = true;
                }
                // If the last real-player troublemaker quit, parents win immediately.
                if (!anyRealTroublemakerLeft)
                {
                    Finish("parents", null, anyTroublemakerAlive
                        ? "the last real troublemaker left the match"
                        : "both troublemakers were grounded", now);
                    return;
                }
                CheckWin(now);
                return;
            }

            // Parent quit: remove them from play. If both real parents of this family
            // have quit, the troublemaker of that family wins.
            p.eliminated = true;
            p.frozenUntil = 0L;
            events.Add("quit|" + p.id + "|" + p.family + "|0|" + p.x + "|" + p.y + "|" + now);

            bool bothParentsGone = true;
            foreach (Player q in players)
            {
                if (q.team != "parents" || q.family != p.family) continue;
                // A parent still counts as present if they are a bot or still connected.
                if (q.isBot || q.connected) { bothParentsGone = false; break; }
            }
            if (bothParentsGone)
            {
                Player child = null;
                foreach (Player q in players)
                    if (q.team == "troublemakers" && q.family == p.family) { child = q; break; }
                Finish("troublemakers", child, "their parents left the match", now);
                return;
            }

            CheckWin(now);
        }

        private void TriggerSprint(Player p, long now)
        {
            p.sprintUntil = now + P2PConfig.SprintDurationMs;
            p.sprintReadyAt = now + P2PConfig.SprintCooldownMs;
            events.Add("sprint|" + p.id + "|" + p.x + "|" + p.y + "|" + now);
        }

        private Player Find(string id)
        {
            foreach (Player p in players) if (p.id == id) return p;
            return null;
        }

        private Player FirstTroublemaker(bool eliminated)
        {
            foreach (Player p in players)
                if (p.team == "troublemakers" && p.eliminated == eliminated) return p;
            return null;
        }

        private Coin NearestCoin(Player from, IList<Player> avoid = null)
        {
            Coin best = null;
            double bestScore = double.PositiveInfinity;
            foreach (Coin coin in coins)
            {
                double score = Dist(coin.x, coin.y, from.x, from.y);
                if (avoid != null)
                    foreach (Player a in avoid)
                        score += Mathf.Max(0f, 6f - Dist(coin.x, coin.y, a.x, a.y)) * 0.8f;
                if (score < bestScore) { bestScore = score; best = coin; }
            }
            return best;
        }

        private void Think(Player p, long now)
        {
            if (now < p.nextThink || now < p.frozenUntil) return;
            // If stuck against a corner/wall, re-plan sooner so the bot can slide/turn.
            bool stuck = (p.intentX != 0 || p.intentY != 0) && Mathf.Abs(p.x - p.lastX) + Mathf.Abs(p.y - p.lastY) < 0.01f;
            p.nextThink = now + (stuck ? 90 : 300 + (int)(Rand() * 180));

            // A bot that is near a floor pickup goes for it instead of its usual route.
            if (freezeRay != null && !p.hasFreezeRay && !p.eliminated && now >= p.respawnAt &&
                Dist(freezeRay.x, freezeRay.y, p.x, p.y) <= P2PConfig.FreezeRayBotSeekRadius)
            {
                Vector2 step = FirstStepTo(p, new Vector2(freezeRay.x, freezeRay.y));
                p.intentX = step.x;
                p.intentY = step.y;
                return;
            }

            // Only kids can eat a Happy Meal, so parent bots ignore it entirely.
            if (p.team == "troublemakers" && !p.eliminated && now >= p.respawnAt)
            {
                HappyMeal meal = null;
                float mealDist = float.PositiveInfinity;
                foreach (HappyMeal m in happyMeals)
                {
                    float dist = Dist(m.x, m.y, p.x, p.y);
                    if (dist < mealDist) { mealDist = dist; meal = m; }
                }
                if (meal != null && mealDist <= P2PConfig.HappyMealBotSeekRadius)
                {
                    Vector2 step = FirstStepTo(p, new Vector2(meal.x, meal.y));
                    p.intentX = step.x;
                    p.intentY = step.y;
                    return;
                }
            }

            if (p.team == "parents")
            {
                Player child = null;
                foreach (Player q in players)
                    if (q.team == "troublemakers" && q.family == p.family && !q.eliminated) { child = q; break; }
                if (child == null) { p.intentX = 0f; p.intentY = 0f; return; }
                if (child != null)
                {
                    float dist = Dist(child.x, child.y, p.x, p.y);
                    Vector2 step = FirstStep(p, child);
                    p.intentX = step.x;
                    p.intentY = step.y;
                    if (dist > 1.3f && dist < 5f && now >= p.sprintReadyAt) TriggerSprint(p, now);
                }
                else
                {
                    Coin coin = NearestCoin(p);
                    Vector2 step = coin == null ? Vector2.zero : FirstStepTo(p, new Vector2(coin.x, coin.y));
                    p.intentX = step.x;
                    p.intentY = step.y;
                }
                BotUseFreezeRay(p, now);
                return;
            }

            Player nearest = null;
            float nearestDist = float.PositiveInfinity;
            var threats = new List<Player>();
            foreach (Player q in players)
                if (q.team == "parents" && q.family == p.family)
                {
                    threats.Add(q);
                    float d = Dist(q.x, q.y, p.x, p.y);
                    if (d < nearestDist) { nearestDist = d; nearest = q; }
                }
            if (nearest != null && nearestDist < 6f)
            {
                Vector2 target = FleeTarget(p, nearest);
                Vector2 step = FirstStepTo(p, target);
                p.intentX = step.x;
                p.intentY = step.y;
                if (nearestDist < 4.5f && now >= p.sprintReadyAt) TriggerSprint(p, now);
            }
            else
            {
                Coin coin = NearestCoin(p, threats);
                Vector2 step = coin == null ? Vector2.zero : FirstStepTo(p, new Vector2(coin.x, coin.y));
                p.intentX = step.x;
                p.intentY = step.y;
            }
            BotUseFreezeRay(p, now);
        }

        private void SpawnCoin(long at)
        {
            if (coins.Count >= P2PConfig.MaxCoins || spawnable.Count == 0) return;
            int idx = spawnable[(int)(Rand() * spawnable.Count)];
            coins.Add(new Coin
            {
                id = nextCoinId++,
                x = (idx % map.cols) + 0.5f,
                y = (idx / map.cols) + 0.5f,
                activeAt = at,
                spawnAt = at,
            });
        }

        public void Tick(long now, float dt)
        {
            if (status != "playing") return;
            tickCount++;
            UpdateActiveEvent(now);

            for (int i = respawns.Count - 1; i >= 0; i--)
            {
                if (now >= respawns[i])
                {
                    respawns.RemoveAt(i);
                    SpawnCoin(now);
                }
            }

            if (freezeRay == null)
            {
                bool carried = false;
                foreach (Player p in players) if (p.hasFreezeRay) { carried = true; break; }
                if (!carried && now >= nextFreezeRayAt) SpawnFreezeRay(now);
            }

            // Each Happy Meal slot owns its own timer, so at most two can be on the map.
            for (int slot = 0; slot < P2PConfig.HappyMealMaxItems; slot++)
            {
                bool spawned = false;
                foreach (HappyMeal m in happyMeals) if (m.slot == slot) { spawned = true; break; }
                if (!spawned && now >= nextHappyMealAt[slot]) SpawnHappyMeal(now, slot);
            }

            foreach (Player p in players)
            {
                // Once a family's troublemaker is out, that family's parents stop acting
                // and remain static until match end (they can still be killed by Chucky).
                if (p.team == "parents" && !ParentsActive(p.family))
                {
                    p.intentX = 0f;
                    p.intentY = 0f;
                    p.sprintHeld = false;
                    p.useHeld = false;
                    continue;
                }

                if (p.isBot) Think(p, now);
                if (p.eliminated || now < p.respawnAt || now < p.frozenUntil) continue;
                float mult = now < p.sprintUntil
                    ? (p.team == "parents" ? P2PConfig.SprintMultiplierParents : P2PConfig.SprintMultiplierTroublemakers)
                    : 1f;
                if (now < p.boostUntil) mult *= P2PConfig.HappyMealSpeedMultiplier;
                if (now < p.slowUntil) mult *= P2PConfig.HappyMealVenenousSpeedMultiplier;
                if (IsEventActive("earthquake", now)) mult *= P2PConfig.EarthquakeSpeedMultiplier;
                float speed = (p.team == "parents" ? P2PConfig.SpeedParents : P2PConfig.SpeedTroublemakers) * mult;
                Move(p, p.intentX, p.intentY, speed, dt);
            }

            if (freezeRay != null)
            {
                foreach (Player p in players)
                {
                    if (p.eliminated || now < p.respawnAt || now < p.frozenUntil) continue;
                    if (p.team == "parents" && !ParentsActive(p.family)) continue;
                    if (Dist(freezeRay.x, freezeRay.y, p.x, p.y) > P2PConfig.FreezeRayPickupRadius) continue;
                    PickupFreezeRay(p, now);
                    break;
                }
            }

            // Happy Meals are consumed on contact and only by the kids who need them.
            for (int i = happyMeals.Count - 1; i >= 0; i--)
            {
                HappyMeal meal = happyMeals[i];
                foreach (Player p in players)
                {
                    if (p.team != "troublemakers" || p.eliminated || now < p.respawnAt || now < p.frozenUntil) continue;
                    if (Dist(meal.x, meal.y, p.x, p.y) > P2PConfig.HappyMealPickupRadius) continue;
                    PickupHappyMeal(p, meal, now);
                    break;
                }
            }

            // Chucky event: slow killer NPC that can one-hit any character.
            if (IsEventActive("chucky", now))
            {
                ThinkChucky(now);
                MoveChucky(dt);
                ResolveChuckyKills(now);
                if (result != null) return;
            }

            foreach (Player p in players)
            {
                if (p.eliminated || now < p.respawnAt || now < p.frozenUntil) continue;
                for (int i = coins.Count - 1; i >= 0; i--)
                {
                    Coin coin = coins[i];
                    if (now < coin.activeAt) continue;
                    if (p.team == "parents" && now < p.nextConfiscateAt) continue;
                    if (Dist(coin.x, coin.y, p.x, p.y) > P2PConfig.CoinPickupRadius) continue;
                    coins.RemoveAt(i);
                    if (p.team == "troublemakers")
                    {
                        p.coins++;
                        stats.coinsCollected++;
                        events.Add("coin|" + p.id + "|" + coin.x + "|" + coin.y + "|" + now);
                    }
                    else
                    {
                        p.nextConfiscateAt = now + P2PConfig.ConfiscateCooldownMs;
                        stats.confiscated++;
                        events.Add("confiscate|" + p.id + "|" + coin.x + "|" + coin.y + "|" + now);
                    }
                    respawns.Add(now + P2PConfig.CoinRespawnMs);
                    break;
                }
            }

            // THE core rule: only the parents of the SAME family can catch their child.
            foreach (Player parent in players)
            {
                if (parent.team != "parents" || now < parent.frozenUntil) continue;
                foreach (Player child in players)
                {
                    if (child.team != "troublemakers" || child.family != parent.family) continue;
                    if (child.eliminated || now < child.respawnAt || now < child.graceUntil) continue;
                    if (Dist(child.x, child.y, parent.x, parent.y) > P2PConfig.CatchRadius) continue;
                    CatchChild(parent, child, now);
                }
            }

            CheckWin(now);
            if (events.Count > P2PConfig.MaxEvents)
                events.RemoveRange(0, events.Count - P2PConfig.MaxEvents);
        }

        private void CatchChild(Player parent, Player child, long now)
        {
            child.lives--;
            stats.catches++;
            lastCatcherId = parent.id;
            lastCaughtId = child.id;
            int dropped = child.coins;
            child.coins = 0;
            for (int i = 0; i < dropped; i++) respawns.Add(now + 200 + i * 45);
            // A grounded carrier loses the item immediately; it is not dropped
            // where they fell. The full respawn window starts from the catch.
            if (child.hasFreezeRay)
            {
                child.hasFreezeRay = false;
                child.useHeld = false;
                ScheduleFreezeRay(now);
            }
            events.Add("catch|" + parent.id + "|" + child.id + "|" + child.family + "|" + dropped + "|"
                       + child.lives + "|" + child.x + "|" + child.y + "|" + now);

            if (child.lives <= 0) child.eliminated = true;
            else
            {
                Vector2 spawn = SpawnOf(child.role);
                child.x = spawn.x;
                child.y = spawn.y;
                child.respawnAt = now + P2PConfig.RespawnMs;
                child.graceUntil = now + P2PConfig.RespawnMs + P2PConfig.GraceMs;
                child.intentX = child.intentY = 0f;
            }
            child.frozenUntil = 0L;
            child.boostUntil = 0L;
            child.slowUntil = 0L;
        }

        private Player TroublemakerOfFamily(string family)
        {
            foreach (Player p in players)
                if (p.team == "troublemakers" && p.family == family) return p;
            return null;
        }

        private bool ParentsActive(string family)
        {
            // Parents stop acting once their own child is dead/caught out.
            Player child = TroublemakerOfFamily(family);
            if (child == null || child.eliminated) return false;
            foreach (Player p in players)
                if (p.team == "parents" && p.family == family && !p.eliminated) return true;
            return false;
        }

        private void CheckWin(long now)
        {
            Player winner = null;
            foreach (Player p in players)
                if (p.team == "troublemakers" && p.coins >= P2PConfig.CoinGoal) { winner = p; break; }
            if (winner != null) { Finish("troublemakers", winner, "reached the coin goal", now); return; }

            bool allOut = true;
            foreach (Player p in players)
                if (p.team == "troublemakers" && !p.eliminated) { allOut = false; break; }
            if (allOut)
            {
                Finish("parents", Find(lastCatcherId), "both troublemakers were grounded", now);
                return;
            }

            // Event rule: if all parents of one family die, that family's troublemaker wins.
            foreach (string family in new[] { "A", "B" })
            {
                Player child = TroublemakerOfFamily(family);
                if (child == null || child.eliminated) continue;
                bool anyParentAlive = false;
                foreach (Player p in players)
                    if (p.team == "parents" && p.family == family && !p.eliminated) { anyParentAlive = true; break; }
                if (!anyParentAlive)
                {
                    Finish("troublemakers", child, "their parents were eliminated", now);
                    return;
                }
            }

            if (now >= endsAt) Finish("parents", null, "time ran out before the coin goal", now);
        }

        private void Finish(string winnerTeam, Player winnerPlayer, string reason, long now)
        {
            if (result != null) return;
            status = "finished";
            // Same speaker rule as the authoritative JS engine, so Solo and
            // Multi P2P show and play exactly the same line as the server.
            Player speaker = winnerTeam == "troublemakers"
                ? winnerPlayer
                : Find(lastCaughtId) ?? FirstTroublemaker(true) ?? FirstTroublemaker(false);
            var standings = new CTTStanding[players.Count];
            for (int i = 0; i < players.Count; i++)
            {
                Player p = players[i];
                standings[i] = new CTTStanding
                {
                    id = p.id, name = p.name, role = p.role, team = p.team,
                    coins = p.coins, lives = p.lives, eliminated = p.eliminated,
                };
            }
            result = new MatchResult
            {
                winnerTeam = winnerTeam,
                winnerId = winnerPlayer == null ? null : winnerPlayer.id,
                winnerName = winnerPlayer == null ? "The parents" : winnerPlayer.name,
                dialogueId = speaker == null ? null : speaker.id,
                dialogueRole = speaker == null ? null : speaker.role,
                reason = reason,
                durationMs = Math.Min(now - startedAt, P2PConfig.GameDurationMs),
                goal = P2PConfig.CoinGoal,
                stats = new CTTStats
                {
                    catches = stats.catches,
                    coinsCollected = stats.coinsCollected,
                    confiscated = stats.confiscated,
                },
                standings = standings,
                finishedAt = now,
            };
            events.Add("finish|" + winnerTeam + "|" + result.winnerId + "|" + now);
        }

        /* ----------------------------- presentation ----------------------------- */

        public CTTState GetSnapshot(long now, bool full)
        {
            var coinList = new List<CTTCoin>();
            foreach (Coin c in coins)
                if (now >= c.activeAt)
                    coinList.Add(new CTTCoin { id = c.id, x = Round2(c.x), y = Round2(c.y) });

            var mealList = new List<CTTHappyMeal>();
            foreach (HappyMeal m in happyMeals)
                mealList.Add(new CTTHappyMeal
                {
                    x = Round2(m.x), y = Round2(m.y), venenous = m.venenous,
                });

            var playerList = new List<CTTPlayer>();
            foreach (Player p in players)
                playerList.Add(new CTTPlayer
                {
                    id = p.id,
                    name = p.name,
                    role = p.role,
                    team = p.team,
                    family = p.family,
                    color = p.color,
                    shape = p.shape,
                    x = Round2(p.x),
                    y = Round2(p.y),
                    coins = p.coins,
                    lives = p.lives,
                    eliminated = p.eliminated,
                    respawnIn = Math.Max(0L, p.respawnAt - now),
                    grace = now < p.graceUntil,
                    sprintIn = Math.Max(0L, p.sprintReadyAt - now),
                    sprinting = now < p.sprintUntil,
                    hasFreezeRay = p.hasFreezeRay,
                    frozen = now < p.frozenUntil,
                    frozenIn = Math.Max(0L, p.frozenUntil - now),
                    boosted = now < p.boostUntil,
                    boostIn = Math.Max(0L, p.boostUntil - now),
                    slowed = now < p.slowUntil,
                    slowIn = Math.Max(0L, p.slowUntil - now),
                    facingX = Round2(p.facingX),
                    facingY = Round2(p.facingY),
                    isBot = p.isBot,
                    connected = p.connected,
                });

            var snap = new CTTState
            {
                status = status,
                now = now,
                tick = tickCount,
                remainingMs = Math.Max(0L, endsAt - now),
                goal = P2PConfig.CoinGoal,
                coins = coinList.ToArray(),
                freezeRay = freezeRay == null ? null : new CTTFreezeRay
                {
                    x = Round2(freezeRay.x), y = Round2(freezeRay.y),
                },
                happyMeals = mealList.ToArray(),
                players = playerList.ToArray(),
                activeEvent = activeEventType == null ? null : new CTTActiveEvent
                {
                    type = activeEventType,
                    endsInMs = Math.Max(0L, activeEventUntil - now),
                    x = Round2(chuckyX),
                    y = Round2(chuckyY),
                },
                result = CttResult,
            };
            if (full)
            {
                var tiles = new char[map.tiles.Length];
                for (int i = 0; i < map.tiles.Length; i++) tiles[i] = map.tiles[i] == 1 ? '1' : '0';
                snap.map = new CTTMap { cols = map.cols, rows = map.rows, tiles = new string(tiles), theme = map.theme };
            }
            return snap;
        }

        public string[] DrainEvents()
        {
            string[] copy = events.ToArray();
            events.Clear();
            return copy;
        }
    }
}
