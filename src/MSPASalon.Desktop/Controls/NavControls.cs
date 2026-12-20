using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace MSPASalon.Desktop.Controls;

/// <summary>
/// Sidebar row (M6b): a Button (click, Enter, Space, focus) whose template draws the icon, the active indicator and,
/// for group headers, the chevron. When <see cref="ShowChevron"/> is set the row reports an expanded/collapsed state
/// to assistive technology through the ExpandCollapse pattern.
/// </summary>
public class NavRowButton : Button
{
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph), typeof(string), typeof(NavRowButton), new PropertyMetadata(null));

    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(
        nameof(IsActive), typeof(bool), typeof(NavRowButton), new PropertyMetadata(false));

    public static readonly DependencyProperty IsCompactProperty = DependencyProperty.Register(
        nameof(IsCompact), typeof(bool), typeof(NavRowButton), new PropertyMetadata(false));

    public static readonly DependencyProperty ShowChevronProperty = DependencyProperty.Register(
        nameof(ShowChevron), typeof(bool), typeof(NavRowButton), new PropertyMetadata(false));

    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(
        nameof(IsExpanded), typeof(bool), typeof(NavRowButton), new PropertyMetadata(false, OnIsExpandedChanged));

    /// <summary>Segoe MDL2 Assets code point; null = text-only row (group children).</summary>
    public string? Glyph { get => (string?)GetValue(GlyphProperty); set => SetValue(GlyphProperty, value); }
    /// <summary>Active marker (selected background + left indicator). Bound to view-model state, never to hover.</summary>
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
    /// <summary>Icon-only layout of the 56 DIP sidebar.</summary>
    public bool IsCompact { get => (bool)GetValue(IsCompactProperty); set => SetValue(IsCompactProperty, value); }
    public bool ShowChevron { get => (bool)GetValue(ShowChevronProperty); set => SetValue(ShowChevronProperty, value); }
    public bool IsExpanded { get => (bool)GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }

    protected override AutomationPeer OnCreateAutomationPeer() => new NavRowButtonAutomationPeer(this);

    private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (UIElementAutomationPeer.FromElement((UIElement)d) is NavRowButtonAutomationPeer peer)
            peer.RaiseExpandedChanged((bool)e.OldValue, (bool)e.NewValue);
    }

    internal void InvokeCommand()
    {
        if (Command is { } c && c.CanExecute(CommandParameter)) c.Execute(CommandParameter);
    }
}

public sealed class NavRowButtonAutomationPeer(NavRowButton owner) : ButtonAutomationPeer(owner), IExpandCollapseProvider
{
    private NavRowButton Row => (NavRowButton)Owner;

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.ExpandCollapse && Row.ShowChevron ? this : base.GetPattern(patternInterface);

    public ExpandCollapseState ExpandCollapseState =>
        Row.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    public void Expand() { if (!Row.IsExpanded) Row.InvokeCommand(); }
    public void Collapse() { if (Row.IsExpanded) Row.InvokeCommand(); }

    internal void RaiseExpandedChanged(bool oldValue, bool newValue) =>
        RaisePropertyChangedEvent(ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            oldValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            newValue ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
}

/// <summary>Attached behaviours of the sidebar: accordion reveal animation and keyboard handling of flyouts.</summary>
public static class NavBehaviors
{
    /// <summary>Animation length of the accordion reveal (DESIGN_SYSTEM DS6: 120–150 ms).</summary>
    public static readonly Duration RevealDuration = new(TimeSpan.FromMilliseconds(130));

    // ------------------------------------------------------------------ accordion

    /// <summary>
    /// Shows/hides a group's child list. Closing is immediate (Collapsed: takes no space and no focus); opening
    /// slides the list in over 130 ms unless Windows animations are turned off (SystemParameters.ClientAreaAnimation).
    /// </summary>
    public static readonly DependencyProperty IsOpenProperty = DependencyProperty.RegisterAttached(
        "IsOpen", typeof(bool), typeof(NavBehaviors), new PropertyMetadata(false, OnIsOpenChanged));

    public static bool GetIsOpen(DependencyObject d) => (bool)d.GetValue(IsOpenProperty);
    public static void SetIsOpen(DependencyObject d, bool value) => d.SetValue(IsOpenProperty, value);

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        if (e.NewValue is not true)
        {
            element.Visibility = Visibility.Collapsed;
            return;
        }

        element.Visibility = Visibility.Visible;
        if (!SystemParameters.ClientAreaAnimation || !element.IsLoaded)
        {
            element.LayoutTransform = Transform.Identity;
            element.Opacity = 1;
            return;
        }

        var scale = new ScaleTransform(1, 0);
        element.LayoutTransform = scale;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var grow = new DoubleAnimation(0, 1, RevealDuration) { EasingFunction = ease };
        grow.Completed += (_, _) => element.LayoutTransform = Transform.Identity;
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
        element.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, RevealDuration) { EasingFunction = ease });
    }

    // ------------------------------------------------------------------ flyouts

    /// <summary>
    /// On a <see cref="Popup"/>: focus moves to its first item when it opens; Escape closes it and returns focus to
    /// the element that opened it (<see cref="Popup.PlacementTarget"/>). Tab cycles inside the flyout.
    /// </summary>
    public static readonly DependencyProperty IsFlyoutProperty = DependencyProperty.RegisterAttached(
        "IsFlyout", typeof(bool), typeof(NavBehaviors), new PropertyMetadata(false, OnIsFlyoutChanged));

    public static bool GetIsFlyout(DependencyObject d) => (bool)d.GetValue(IsFlyoutProperty);
    public static void SetIsFlyout(DependencyObject d, bool value) => d.SetValue(IsFlyoutProperty, value);

    private static void OnIsFlyoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not Popup popup) return;
        popup.Opened -= OnFlyoutOpened;
        popup.PreviewKeyDown -= OnFlyoutKeyDown;
        if (e.NewValue is not true) return;
        popup.Opened += OnFlyoutOpened;
        popup.PreviewKeyDown += OnFlyoutKeyDown;
    }

    private static void OnFlyoutOpened(object? sender, EventArgs e)
    {
        if (sender is not Popup { Child: FrameworkElement child }) return;
        KeyboardNavigation.SetTabNavigation(child, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetDirectionalNavigation(child, KeyboardNavigationMode.Cycle);
        child.Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            child.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)));
    }

    private static void OnFlyoutKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || sender is not Popup popup) return;
        e.Handled = true;
        popup.SetCurrentValue(Popup.IsOpenProperty, false);
        // SetCurrentValue keeps the two-way binding; push the closed state to the view model explicitly.
        popup.GetBindingExpression(Popup.IsOpenProperty)?.UpdateSource();
        (popup.PlacementTarget as IInputElement)?.Focus();
    }
}
