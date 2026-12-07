using System.Collections.Generic;
using UnityEngine;

namespace CatchTheTroublemaker
{
    public static class CTTConfig
    {
        public const string NamePrefKey = "ctt_unity_name";

        /// <summary>Minimum number of real (non-bot) players to start a P2P multiplayer match.</summary>
        public const int P2pMinRealPlayers = 2;

        public static readonly string[] RoleOrder =
        {
            "fatherA", "motherA", "troublemakerA",
            "fatherB", "motherB", "troublemakerB",
        };

        private static readonly Dictionary<string, string> RoleColors = new Dictionary<string, string>
        {
            { "fatherA", "#ff8a5b" }, { "motherA", "#ffd166" }, { "troublemakerA", "#ef476f" },
            { "fatherB", "#4cc9f0" }, { "motherB", "#8ac4ff" }, { "troublemakerB", "#9b5de5" },
        };

        // Accents sampled from the four playable families' art. They keep the
        // menus visually tied to the cast while A/B role colours stay untouched.
        private static readonly Dictionary<string, string> FamilyColors = new Dictionary<string, string>
        {
            { "ClassicCaillou", "#7fc46a" }, { "EmilyAnderson", "#a06be0" },
            { "JonathanJohnson", "#4fc3b0" }, { "LittleBill", "#f2933f" },
        };

        private static readonly Dictionary<string, string> RoleShort = new Dictionary<string, string>
        {
            { "fatherA", "FA" }, { "motherA", "MA" }, { "troublemakerA", "TA" },
            { "fatherB", "FB" }, { "motherB", "MB" }, { "troublemakerB", "TB" },
        };

        private static readonly Dictionary<string, string> RoleShapes = new Dictionary<string, string>
        {
            { "fatherA", "square" }, { "motherA", "triangle" }, { "troublemakerA", "star" },
            { "fatherB", "square" }, { "motherB", "triangle" }, { "troublemakerB", "star" },
        };

        public static Color ColorOf(string role, bool highContrast = false)
        {
            if (highContrast)
            {
                switch (role)
                {
                    case "fatherA": return new Color(1f, 0.45f, 0.1f);
                    case "motherA": return new Color(1f, 1f, 0f);
                    case "troublemakerA": return new Color(1f, 0.2f, 0.55f);
                    case "fatherB": return new Color(0f, 1f, 1f);
                    case "motherB": return new Color(0.6f, 0.85f, 1f);
                    case "troublemakerB": return new Color(1f, 0.3f, 1f);
                }
            }
            return Parse(RoleColors.ContainsKey(role) ? RoleColors[role] : "#ffffff");
        }

        /// <summary>Accent sampled from a family's art; used by menu cards and ribbons.</summary>
        public static Color FamilyColor(string familyId)
        {
            if (familyId != null && FamilyColors.TryGetValue(familyId, out string hex))
                return Parse(hex);
            return Parse("#ffd166");
        }

        public static string ShortOf(string role) =>
            RoleShort.ContainsKey(role) ? RoleShort[role] : "?";

        public static string ShapeOf(string role) =>
            RoleShapes.ContainsKey(role) ? RoleShapes[role] : "square";

        public static string RoleName(string role, string lang)
        {
            bool ca = lang == "ca";
            bool es = lang == "es";
            switch (role)
            {
                case "fatherA": return ca ? "Pare A" : es ? "Papá A" : "Dad A";
                case "motherA": return ca ? "Mare A" : es ? "Mamá A" : "Mum A";
                case "troublemakerA": return ca ? "Entremaliat A" : es ? "Travesura A" : "Troublemaker A";
                case "fatherB": return ca ? "Pare B" : es ? "Papá B" : "Dad B";
                case "motherB": return ca ? "Mare B" : es ? "Mamá B" : "Mum B";
                case "troublemakerB": return ca ? "Entremaliat B" : es ? "Travesura B" : "Troublemaker B";
                default: return ca ? "Sense rol" : es ? "Sin rol" : "No role";
            }
        }

        public static string TeamName(string team, string lang)
        {
            bool ca = lang == "ca";
            bool es = lang == "es";
            if (team == "parents") return ca ? "Pares" : es ? "Padres" : "Parents";
            if (team == "troublemakers") return ca ? "Entremaliats" : es ? "Travesuras" : "Troublemakers";
            return team;
        }

        public static Color Parse(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.white;
        }

        private static readonly Dictionary<string, string[]> Texts = new Dictionary<string, string[]>
        {
            { "title", new[] { "CATCH THE TROUBLEMAKER", "CATCH THE TROUBLEMAKER", "CATCH THE TROUBLEMAKER" } },
            { "tagline", new[] { "One kid. Fifty coins. Two very tired parents.", "Un nen. Cinquanta monedes. Dos pares molt cansats.", "Un niño. Cincuenta monedas. Dos padres muy cansados." } },
            { "name", new[] { "Your name", "El teu nom", "Tu nombre" } },
            { "createP2p", new[] { "CREATE P2P ROOM", "CREA SALA P2P", "CREAR SALA P2P" } },
            { "kindSolo", new[] { "P2P: SOLO", "P2P: SOL", "P2P: SOLO" } },
            { "kindMulti", new[] { "P2P: MULTI", "P2P: MULTI", "P2P: MULTI" } },
            { "playSolo", new[] { "PLAY SOLO", "JUGAR SOL", "JUGAR SOLO" } },
            { "p2pSoloCaption", new[] { "P2P SOLO  -  pick a character; the other seats are bots", "P2P SOL  -  tria un personatge; els altres llocs són bots", "P2P SOLO  -  elige un personaje; los demás sitios son bots" } },
            { "p2pMultiCaption", new[] { "P2P MULTI  -  share the 5-letter code (2 real players minimum)", "P2P MULTI  -  comparteix el codi de 5 lletres (mínim 2 jugadors reals)", "P2P MULTI  -  comparte el código de 5 letras (mínimo 2 jugadores reales)" } },
            { "p2pSoloHint", new[] { "Solo: choose a role in the lobby, then START. Empty seats are bots.", "Sol: tria un rol a la sala i prem COMENÇAR. Els llocs lliures són bots.", "Solo: elige un rol en la sala y pulsa EMPEZAR. Los sitios libres son bots." } },
            { "p2pMultiHint", new[] { "Multiplayer: everyone joins with the same code; START needs 2 real players.", "Multijugador: tots s'uneixen amb el mateix codi; calen 2 jugadors reals per COMENÇAR.", "Multijugador: todos se unen con el mismo código; hacen falta 2 jugadores reales para EMPEZAR." } },
            { "soloMode", new[] { "SOLO MODE", "MODE SOL", "MODO SOLO" } },
            { "youPlusBots", new[] { "YOU + 5 BOTS", "TU + 5 BOTS", "TÚ + 5 BOTS" } },
            { "needTwo", new[] { "At least 2 real players are needed to start (empty seats become bots).", "Calen almenys 2 jugadors reals per començar (els llocs lliures són bots).", "Hacen falta al menos 2 jugadores reales para empezar (los sitios libres serán bots)." } },
            { "needRoles", new[] { "Everyone must choose a role before starting.", "Tothom ha de triar un personatge abans de començar.", "Todo el mundo debe elegir un personaje antes de empezar." } },
            { "chooseFamilies", new[] { "CHOOSE THE TWO FAMILIES", "TRIA LES DUES FAMÍLIES", "ELIGE LAS DOS FAMILIAS" } },
            { "familyHint", new[] { "Host picks two different families. Click a chosen one to remove it.", "L'amfitrió tria dues famílies diferents. Prem una de triada per treure-la.", "El anfitrión elige dos familias distintas. Pulsa una elegida para quitarla." } },
            { "needFamilies", new[] { "Choose two different families before starting.", "Tria dues famílies diferents abans de començar.", "Elige dos familias distintas antes de empezar." } },
            { "familyA", new[] { "FAMILY A", "FAMÍLIA A", "FAMILIA A" } },
            { "familyB", new[] { "FAMILY B", "FAMÍLIA B", "FAMILIA B" } },
            { "onlyHost", new[] { "Only the room creator can start the match.", "Només qui crea la sala pot començar la partida.", "Solo quien crea la sala puede empezar la partida." } },
            { "hostLeft", new[] { "The host left. Returning to menu.", "L'amfitrió ha marxat. Tornant al menú.", "El anfitrión se fue. Volviendo al menú." } },
            { "waitHost", new[] { "Waiting for the room creator to start…", "Esperant que qui crea la sala comenci…", "Esperando a que quien creó la sala empiece…" } },
            { "join", new[] { "JOIN ROOM", "UNIR-SE", "UNIRSE" } },
            { "rules", new[] {
                "RULES  -  A troublemaker wins at 50 coins. Parents win by grounding both kids (3 catches each) or on time. Only a child's OWN parents can catch them. Caught kids drop every coin.",
                "REGLES  -  Un entremaliat guanya en arribar a 50 monedes. Els pares guanyen si castiguen els dos nens (3 captures cadascun) o per temps. Només els pares propis poden agafar el seu fill. Els nens atrapats perden totes les monedes.",
                "REGLAS  -  Una travesura gana al llegar a 50 monedas. Los padres ganan si castigan a los dos niños (3 capturas cada uno) o por tiempo. Solo los padres propios pueden atrapar a su hijo. Los niños atrapados pierden todas las monedas." } },
            { "roomCode", new[] { "ROOM CODE", "CODI DE SALA", "CÓDIGO DE SALA" } },
            { "players", new[] { "PLAYERS", "JUGADORS", "JUGADORES" } },
            { "chooseRole", new[] { "CHOOSE YOUR ROLE  (free seats are bots)", "TRIA EL TEU ROL  (els llocs lliures són bots)", "ELIGE TU ROL  (los sitios libres son bots)" } },
            { "start", new[] { "START GAME", "COMENÇAR", "EMPEZAR" } },
            { "leave", new[] { "LEAVE", "SORTIR", "SALIR" } },
            { "free", new[] { "free - bot", "lliure - bot", "libre - bot" } },
            { "host", new[] { "HOST", "AMFITRIÓ", "ANFITRIÓN" } },
            { "you", new[] { "YOU", "TU", "TÚ" } },
            { "youAre", new[] { "YOU ARE", "ETS", "ERES" } },
            { "timeLeft", new[] { "TIME LEFT", "TEMPS RESTANT", "TIEMPO RESTANTE" } },
            { "sprint", new[] { "SPRINT", "ESPRINT", "ESPRINTAR" } },
            { "ready", new[] { "READY", "A PUNT", "LISTO" } },
            { "moveHint", new[] { "WASD / Arrows: move    Space: sprint    F: freeze ray", "WASD / Fletxes: moure't    Espai: esprint    F: raig congelador", "WASD / Flechas: moverte    Espacio: esprintar    F: rayo congelador" } },
            { "freeze", new[] { "FREEZE", "CONGELA", "CONGELAR" } },
            { "freezeReady", new[] { "FREEZE RAY READY", "RAIG CONGELADOR A PUNT", "RAYO CONGELADOR LISTO" } },
            { "freezeHeld", new[] { "FREEZE RAY - press F", "RAIG CONGELADOR - prem F", "RAYO CONGELADOR - pulsa F" } },
            { "freezeFrozen", new[] { "FROZEN", "CONGELAT", "CONGELADO" } },
            { "mealBoost", new[] { "SPEED BOOST", "ACCELERACIÓ", "ACELERACIÓN" } },
            { "mealPickup", new[] { "HAPPY MEAL! +1 LIFE", "HAPPY MEAL! +1 LIFE", "HAPPY MEAL! +1 LIFE" } },
            { "mealVenenousPickup", new[] { "VENENOUS HAPPY MEAL! -1 LIFE AND SLOWED", "VENENOUS HAPPY MEAL! -1 LIFE AND SLOWED", "VENENOUS HAPPY MEAL! -1 LIFE AND SLOWED" } },
            { "mealVenenousOut", new[] { "VENENOUS HAPPY MEAL! YOU ARE OUT", "VENENOUS HAPPY MEAL! YOU ARE OUT", "VENENOUS HAPPY MEAL! YOU ARE OUT" } },
            { "mealSlow", new[] { "SLOWED", "ALENTIT", "RALENTIZADO" } },
            { "eventEarthquake", new[] { "EARTHQUAKE", "TERRATRÈMOL", "TERREMOTO" } },
            { "eventChucky", new[] { "CHUCKY IS HERE!", "HA ARRIBAT CHUCKY!", "¡CHUCKY ESTÁ AQUÍ!" } },
            { "eventEndsIn", new[] { "ends in", "acaba en", "termina en" } },
            { "gameOver", new[] { "GAME OVER", "FI DE LA PARTIDA", "FIN DE LA PARTIDA" } },
            { "parentsWin", new[] { "THE PARENTS WIN!", "ELS PARES GUANYEN!", "¡LOS PADRES GANAN!" } },
            { "kidsWin", new[] { "ESCAPES WITH THE COINS!", "SE'N SURT AMB LES MONEDES!", "¡SE ESCAPA CON LAS MONEDAS!" } },
            { "reasonGoal", new[] { "Fifty coins, straight into the pockets.", "Cinquanta monedes directes a les butxaques.", "Cincuenta monedas directas a los bolsillos." } },
            { "reasonCaught", new[] { "Both troublemakers were grounded.", "Els dos entremaliats han estat castigats.", "Las dos travesuras han sido castigadas." } },
            { "reasonTimeout", new[] { "Time ran out before the coin goal.", "El temps s'ha acabat abans de la meta.", "El tiempo se acabó antes de la meta." } },
            { "playAgain", new[] { "PLAY AGAIN", "JUGAR DE NOU", "JUGAR DE NUEVO" } },
            { "backHome", new[] { "BACK HOME", "TORNAR A L'INICI", "VOLVER AL INICIO" } },
            { "duration", new[] { "DURATION", "DURADA", "DURACIÓN" } },
            { "catches", new[] { "CATCHES", "CAPTURES", "CAPTURAS" } },
            { "collected", new[] { "COINS", "MONEDES", "MONEDAS" } },
            { "confiscated", new[] { "CONFISCATED", "CONFISCADES", "CONFISCADAS" } },
            { "spectator", new[] { "SPECTATOR", "ESPECTADOR", "ESPECTADOR" } },
            { "spectatorOut", new[] { "YOU'RE OUT - SPECTATING", "ETS FORA - ESPECTADOR", "ESTÁS FUERA - ESPECTADOR" } },
            { "spectatorHint", new[] {
                "Free camera: WASD / arrows or drag to pan - scroll or +/- to zoom - R / Home to reset",
                "Càmera lliure: WASD / fletxes o arrossega per moure - roda o +/- per ampliar - R / Home per reset",
                "Cámara libre: WASD / flechas o arrastra para mover - rueda o +/- para ampliar - R / Inicio para reiniciar" } },
            { "spectatorHintShort", new[] { "GHOST CAMERA", "CÀMERA ESPECTRE", "CÁMARA FANTASMA" } },
            { "ghostIn", new[] { "Ghost camera in {0}s", "Càmera espectre en {0}s", "Cámara fantasma en {0}s" } },
            { "ghostSoon", new[] { "GHOST CAMERA…", "CÀMERA ESPECTRE…", "CÁMARA FANTASMA…" } },
            { "paused", new[] { "PAUSED", "PAUSAT", "PAUSADO" } },
            { "pauseHint", new[] { "Only your screen is paused. The match keeps running. Esc: resume", "Només la teva pantalla està en pausa. La partida continua. Esc: reprendre", "Solo tu pantalla está en pausa. La partida sigue. Esc: reanudar" } },
            { "resume", new[] { "RESUME", "REPRENDRE", "REANUDAR" } },
            { "restartMatch", new[] { "RESTART MATCH", "RECOMENÇAR LA PARTIDA", "REINICIAR LA PARTIDA" } },
            { "exitMenu", new[] { "EXIT TO MENU", "SORTIR AL MENÚ", "SALIR AL MENÚ" } },
            { "exitDesktop", new[] { "EXIT TO DESKTOP", "SORTIR A L'ESCRIPTORI", "SALIR AL ESCRITORIO" } },
            { "lang", new[] { "ES / CA / EN", "ES / CA / EN", "ES / CA / EN" } },
            { "contrast", new[] { "HIGH CONTRAST", "ALT CONTRAST", "ALTO CONTRASTE" } },
            { "invalidCode", new[] { "A room code has 5 characters.", "Un codi de sala té 5 caràcters.", "Un código de sala tiene 5 caracteres." } },
        };

        public static string Tr(string key, string lang)
        {
            if (!Texts.ContainsKey(key)) return key;
            int idx = lang == "ca" ? 1 : lang == "es" ? 2 : 0;
            var arr = Texts[key];
            if (idx >= arr.Length) idx = 0;
            return arr[idx];
        }

        public static string Tr(string key, bool catalan) => Tr(key, catalan ? "ca" : "en");

    }
}
