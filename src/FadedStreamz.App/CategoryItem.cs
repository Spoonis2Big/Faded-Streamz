using CommunityToolkit.Mvvm.ComponentModel;

namespace FadedStreamz.App;

public enum CategoryKind { All, Favorites, Group, Uncategorized }

/// <summary>An entry in the category list shown before the channel list.</summary>
public partial class CategoryItem(CategoryKind kind, string name, string glyph, string? group = null) : ObservableObject
{
    public CategoryKind Kind { get; } = kind;
    public string Name { get; } = name;
    public string Glyph { get; } = glyph;

    /// <summary>The playlist group-title this category matches (only for <see cref="CategoryKind.Group"/>).</summary>
    public string? Group { get; } = group;

    [ObservableProperty] private int _count;

    public bool Includes(ChannelItem channel) => Kind switch
    {
        CategoryKind.All => true,
        CategoryKind.Favorites => channel.IsFavorite,
        CategoryKind.Uncategorized => channel.Group is null,
        _ => channel.Group == Group,
    };
}
