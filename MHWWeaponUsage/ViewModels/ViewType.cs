using System;
using System.Collections.Generic;
using System.Linq;
using MHWildsSaveUtils;

namespace MHWWeaponUsage.ViewModels;

public enum Sorting
{
    Tree,
    UsageAscending,
    UsageDescending
}

/// <summary>
/// Sorting of the secondary weapon row. It offers everything <see cref="Sorting"/> does, plus the
/// option of keeping the same weapon order as the main row, which makes the two rows readable as
/// columns.
/// </summary>
public enum SubSorting
{
    FollowMain,
    Tree,
    UsageAscending,
    UsageDescending
}

public static class SubSortingExtensions
{
    /// <summary>
    /// The plain sorting this mode stands for, or null when the row should follow the main one.
    /// </summary>
    public static Sorting? ToSorting(this SubSorting subSorting) => subSorting switch
    {
        SubSorting.FollowMain => null,
        SubSorting.Tree => Sorting.Tree,
        SubSorting.UsageAscending => Sorting.UsageAscending,
        SubSorting.UsageDescending => Sorting.UsageDescending,
        _ => throw new ArgumentOutOfRangeException(nameof(subSorting), subSorting, "Unknown secondary weapon sorting.")
    };
}

/// <summary>
/// What the main view shows: either one of the game's quest categories, or one of the two
/// aggregates the game itself offers.
/// </summary>
public enum ViewType
{
    /// <summary>Every category, arena included. The default.</summary>
    AllQuests,

    /// <summary>Every category but the arena ones, which is the game's own default view.</summary>
    AllNonArenaQuests,

    Assignments,
    OptionalQuests,
    FieldSurvey,
    EventQuests,
    Investigations,
    FreeChallengeQuests,
    ArenaQuests,
    ChallengeQuests,
}

public static class ViewTypeExtensions
{
    /// <summary>
    /// The views in the order the selector lists them: the two aggregates first, then the
    /// categories in the game's own order.
    /// </summary>
    public static readonly ViewType[] All = Enum.GetValues<ViewType>();

    private static readonly Dictionary<ViewType, QuestCategory> categories =
        QuestCategoryExtensions.DisplayOrder.ToDictionary(x => Enum.Parse<ViewType>(x.ToString()), x => x);

    /// <summary>
    /// The quest category this view stands for, or null when the view is one of the aggregates.
    /// </summary>
    public static QuestCategory? ToQuestCategory(this ViewType viewType)
        => categories.TryGetValue(viewType, out QuestCategory category) ? category : null;

    public static string ToDisplayName(this ViewType viewType) => viewType switch
    {
        ViewType.AllNonArenaQuests => "All Non-Arena Quests",
        ViewType.AllQuests => "All Quests",
        _ => viewType.ToQuestCategory()?.ToDisplayName() ?? viewType.ToString()
    };
}
