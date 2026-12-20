using CommunityToolkit.Mvvm.ComponentModel;

namespace MSPASalon.Presentation.ViewModels;

/// <summary>
/// Navigation destination. A page destination opens (or re-activates) a tab with the same <see cref="Key"/>;
/// an action destination (<c>action:*</c>, e.g. backup) runs a command and never becomes a tab.
/// <see cref="Glyph"/> is a Segoe MDL2 Assets code point; the sidebar shows children as text only (M6b),
/// the glyph is still used by dashboard shortcuts.
/// </summary>
public sealed class NavItem(string section, string title, string key, string glyph, string? permission, string? milestone = null)
    : ObservableObject
{
    private bool _isSelected;

    /// <summary>Title of the sidebar group the destination belongs to.</summary>
    public string Section { get; } = section;
    public string Title { get; } = title;
    public string Key { get; } = key;
    public string Glyph { get; } = glyph;
    public string? Permission { get; } = permission;
    public string? Milestone { get; } = milestone;

    public bool IsComingSoon => Milestone is not null;
    public bool IsAction => Key.StartsWith("action:", StringComparison.Ordinal);
    public string ToolTip => IsComingSoon ? $"{Title} (tersedia di {Milestone})" : Title;

    /// <summary>True when this destination is the active tab. Driven by the shell only (never by hover or focus).</summary>
    public bool IsSelected { get => _isSelected; internal set => SetProperty(ref _isSelected, value); }

    public override string ToString() => Title;
}

/// <summary>
/// Sidebar group (M6b multi-expand accordion). Each group keeps its own <see cref="IsExpanded"/>
/// (<see cref="ShellViewModel.ExpandedGroupIds"/>); expanding a group never changes the active page.
/// A direct group (Dashboard) has no children: its header opens <see cref="Direct"/>.
/// </summary>
public sealed class NavGroup : ObservableObject
{
    private bool _isExpanded;
    private bool _isFlyoutOpen;
    private bool _isActive;
    private bool _isCompact;

    public NavGroup(string id, string title, string glyph, IReadOnlyList<NavItem> items, bool isDirect = false)
    {
        Id = id;
        Title = title;
        Glyph = glyph;
        Items = items;
        Direct = isDirect ? items.Single() : null;
    }

    public string Id { get; }
    public string Title { get; }
    public string Glyph { get; }
    public IReadOnlyList<NavItem> Items { get; }
    public NavItem? Direct { get; }
    public bool IsDirect => Direct is not null;
    public bool HasChildren => !IsDirect;

    /// <summary>Expanded state in the wide sidebar; independent per group and kept while the sidebar is compact.</summary>
    public bool IsExpanded
    {
        get => _isExpanded;
        internal set { if (SetProperty(ref _isExpanded, value)) RaiseDerived(); }
    }

    /// <summary>Labelled flyout of the compact sidebar. Two-way: the view closes it on an outside click.</summary>
    public bool IsFlyoutOpen
    {
        get => _isFlyoutOpen;
        set { if (SetProperty(ref _isFlyoutOpen, value)) RaiseDerived(); }
    }

    /// <summary>The active tab is this group's destination (or one of its children).</summary>
    public bool IsActive
    {
        get => _isActive;
        internal set { if (SetProperty(ref _isActive, value)) RaiseDerived(); }
    }

    /// <summary>Mirrors <see cref="ShellViewModel.IsNavCollapsed"/>.</summary>
    public bool IsCompact
    {
        get => _isCompact;
        internal set { if (SetProperty(ref _isCompact, value)) RaiseDerived(); }
    }

    /// <summary>Children are listed under the header (wide sidebar, group open).</summary>
    public bool ShowChildren => HasChildren && IsExpanded && !IsCompact;

    /// <summary>Expanded state as exposed to the chevron and to assistive technology (accordion or flyout).</summary>
    public bool IsHeaderExpanded => HasChildren && (IsCompact ? IsFlyoutOpen : IsExpanded);

    /// <summary>
    /// The header itself carries the active marker: always for Dashboard and in the compact sidebar; in the wide
    /// sidebar only while the group is closed (when open, the active child is marked instead).
    /// </summary>
    public bool ShowActiveMark => IsActive && (IsDirect || IsCompact || !IsExpanded);

    private void RaiseDerived()
    {
        OnPropertyChanged(nameof(ShowChildren));
        OnPropertyChanged(nameof(IsHeaderExpanded));
        OnPropertyChanged(nameof(ShowActiveMark));
    }
}
