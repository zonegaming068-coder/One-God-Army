using System.Collections.Generic;
using UnityEngine;

namespace OneGodArmy
{
    /// <summary>
    /// Root content catalogue. Generated into Assets/_Game/Resources/OneGodArmy/GameDatabase.asset by the
    /// editor menu "One God Army/Regenerate Content Assets". If the asset is missing the game builds the
    /// same default content in memory, so the project always runs.
    /// </summary>
    [CreateAssetMenu(menuName = "One God Army/Game Database", fileName = "GameDatabase")]
    public class GameDatabase : ScriptableObject
    {
        public GameConfig config;
        public List<GodDefinition> gods = new List<GodDefinition>();
        public List<BlessingDefinition> blessings = new List<BlessingDefinition>();
        public List<ChestDefinition> chests = new List<ChestDefinition>();
        public List<WorldDefinition> worlds = new List<WorldDefinition>();
        public List<QuestSpec> quests = new List<QuestSpec>();
        public List<AchievementSpec> achievements = new List<AchievementSpec>();

        Dictionary<string, HeroDefinition> heroLookup;
        Dictionary<GodId, GodDefinition> godLookup;

        public const string ResourcePath = "OneGodArmy/GameDatabase";

        static GameDatabase instance;
        public static GameDatabase Instance
        {
            get
            {
                if (instance != null) return instance;
                instance = Resources.Load<GameDatabase>(ResourcePath);
                if (instance == null || instance.gods.Count == 0 || instance.config == null)
                {
                    instance = DefaultContent.Build();
                }
                instance.BuildLookups();
                return instance;
            }
        }

        public void BuildLookups()
        {
            heroLookup = new Dictionary<string, HeroDefinition>();
            godLookup = new Dictionary<GodId, GodDefinition>();
            foreach (var g in gods)
            {
                if (g == null) continue;
                godLookup[g.id] = g;
                foreach (var h in g.heroes)
                    if (h != null) heroLookup[h.id] = h;
            }
        }

        public HeroDefinition Hero(string id) => id != null && heroLookup.TryGetValue(id, out var h) ? h : null;
        public GodDefinition God(GodId id) => godLookup.TryGetValue(id, out var g) ? g : null;
        public ChestDefinition Chest(ChestId id) => chests.Find(c => c.id == id);
        public WorldDefinition World(int index) => index >= 0 && index < worlds.Count ? worlds[index] : null;
        public IEnumerable<HeroDefinition> AllHeroes => heroLookup.Values;
    }
}
