namespace MHWildsSaveUtils;

/// <summary>
/// The quest categories the hunter profile keeps weapon usage counters for.
/// </summary>
public enum QuestCategory
{
    Assignments,
    OptionalQuests,
    FieldSurvey,
    EventQuests,
    Investigations,
    FreeChallengeQuests,
    ArenaQuests,
    ChallengeQuests,

    /// <summary>
    /// A category the save data holds but this program does not know about yet, most likely one
    /// added by a game update.
    /// </summary>
    Unknown,
}

public static class QuestCategoryExtensions
{
    /// <summary>
    /// Maps the identifiers found in the save data to the categories they stand for.
    /// </summary>
    /// <remarks>
    /// Identified by matching the quest counts against the ones the game displays. 'Challenge
    /// Quests' is missing: the only save available to identify it had never played one, so the
    /// game had left its identifier at zero.
    /// </remarks>
    private static readonly Dictionary<uint, QuestCategory> categoriesById = new()
    {
        [0xBF84B880] = QuestCategory.Assignments,
        [0xADA3CE80] = QuestCategory.OptionalQuests,
        [0xB6339380] = QuestCategory.FieldSurvey,
        [0x3D266CC0] = QuestCategory.EventQuests,
        [0x23327A80] = QuestCategory.Investigations,
        [0x8848AB80] = QuestCategory.FreeChallengeQuests,
        [0x67A30000] = QuestCategory.ArenaQuests,
    };

    /// <summary>
    /// The categories the game leaves out of its 'All Non-Arena Quests' totals.
    /// </summary>
    private static readonly HashSet<QuestCategory> arenaCategories =
    [
        QuestCategory.FreeChallengeQuests,
        QuestCategory.ArenaQuests,
        QuestCategory.ChallengeQuests,
    ];

    private static readonly Dictionary<QuestCategory, string> displayNames = new()
    {
        [QuestCategory.Assignments] = "Assignments",
        [QuestCategory.OptionalQuests] = "Optional Quests",
        [QuestCategory.FieldSurvey] = "Field Survey",
        [QuestCategory.EventQuests] = "Event Quests",
        [QuestCategory.Investigations] = "Investigations",
        [QuestCategory.FreeChallengeQuests] = "Free Challenge Quests",
        [QuestCategory.ArenaQuests] = "Arena Quests",
        [QuestCategory.ChallengeQuests] = "Challenge Quests",
        [QuestCategory.Unknown] = "Unknown",
    };

    /// <summary>
    /// The categories in the order the game lists them.
    /// </summary>
    public static readonly QuestCategory[] DisplayOrder =
    [
        QuestCategory.Assignments,
        QuestCategory.OptionalQuests,
        QuestCategory.FieldSurvey,
        QuestCategory.EventQuests,
        QuestCategory.Investigations,
        QuestCategory.FreeChallengeQuests,
        QuestCategory.ArenaQuests,
        QuestCategory.ChallengeQuests,
    ];

    public static QuestCategory FromId(uint categoryFixedId)
        => categoriesById.GetValueOrDefault(categoryFixedId, QuestCategory.Unknown);

    /// <summary>
    /// Whether the category is one of the arena ones, which the game's default totals leave out.
    /// </summary>
    public static bool IsArena(this QuestCategory category) => arenaCategories.Contains(category);

    public static string ToDisplayName(this QuestCategory category) => displayNames[category];
}
