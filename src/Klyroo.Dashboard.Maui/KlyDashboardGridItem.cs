namespace Klyroo.Dashboard.Maui;

/// <summary>
/// A block of a <see cref="KlyDashboardGrid"/> with a <see cref="KlyDashboardGrid.Layout"/>: it takes the cells the layout gives its <see cref="ItemId"/> and, in an editable grid, carries the grip,
/// the corner and the button that move and resize it. In a grid without a layout it shows its block as it is, with the <see cref="KlyDashboardCard.Span"/> of the block.
/// </summary>
/// <remarks>The identifier is <see cref="ItemId"/>, not <c>Id</c> as in the Blazor package, because every MAUI element already has an <c>Id</c>.</remarks>
[ContentProperty(nameof(Body))]
public class KlyDashboardGridItem : ContentView
{
    /// <summary>Identifies <see cref="ItemId"/>.</summary>
    public static readonly BindableProperty ItemIdProperty = BindableProperty.Create(nameof(ItemId), typeof(string), typeof(KlyDashboardGridItem), null, propertyChanged: (b, old, _) => ((KlyDashboardGridItem)b).ParentGrid?.ItemChanged((KlyDashboardGridItem)b, (string?)old));
    /// <summary>Identifies <see cref="Label"/>.</summary>
    public static readonly BindableProperty LabelProperty = Prop<string?>(nameof(Label), null);
    /// <summary>Identifies <see cref="W"/>.</summary>
    public static readonly BindableProperty WProperty = Prop(nameof(W), 4);
    /// <summary>Identifies <see cref="H"/>.</summary>
    public static readonly BindableProperty HProperty = Prop(nameof(H), 3);
    /// <summary>Identifies <see cref="MinW"/>.</summary>
    public static readonly BindableProperty MinWProperty = Prop(nameof(MinW), 1);
    /// <summary>Identifies <see cref="MinH"/>.</summary>
    public static readonly BindableProperty MinHProperty = Prop(nameof(MinH), 1);
    /// <summary>Identifies <see cref="MaxW"/>.</summary>
    public static readonly BindableProperty MaxWProperty = Prop<int?>(nameof(MaxW), null);
    /// <summary>Identifies <see cref="MaxH"/>.</summary>
    public static readonly BindableProperty MaxHProperty = Prop<int?>(nameof(MaxH), null);
    /// <summary>Identifies <see cref="Static"/>.</summary>
    public static readonly BindableProperty StaticProperty = Prop(nameof(Static), false);
    /// <summary>Identifies <see cref="Body"/>.</summary>
    public static readonly BindableProperty BodyProperty = BindableProperty.Create(nameof(Body), typeof(View), typeof(KlyDashboardGridItem), null, propertyChanged: (b, old, value) => ((KlyDashboardGridItem)b).OnBodySet((View?)old, (View?)value));

    private readonly Grid _root = new();
    private ScrollView? _scroll;
    private Border? _outline;
    private Border? _tools;
    private DashboardTapArea? _button;

    /// <summary>Creates an item.</summary>
    public KlyDashboardGridItem()
    {
        Content = _root;
    }

    /// <summary>The identifier of the block in the <see cref="KlyDashboardGrid.Layout"/> of its grid. Required, and unique in the grid: a block without one is shown under the layout and cannot be moved.</summary>
    public string? ItemId { get => (string?)GetValue(ItemIdProperty); set => SetValue(ItemIdProperty, value); }

    /// <summary>The name of the block in the accessible name of its button and in the announcements (<c>Move Revenue</c>). Defaults to <see cref="ItemId"/>; give the title of the block.</summary>
    public string? Label { get => (string?)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }

    /// <summary>The width in columns of a block the layout does not name yet. Defaults to 4.</summary>
    public int W { get => (int)GetValue(WProperty); set => SetValue(WProperty, value); }

    /// <summary>The height in rows of a block the layout does not name yet. Defaults to 3.</summary>
    public int H { get => (int)GetValue(HProperty); set => SetValue(HProperty, value); }

    /// <summary>The narrowest the user can make the block, in columns. Defaults to 1.</summary>
    public int MinW { get => (int)GetValue(MinWProperty); set => SetValue(MinWProperty, value); }

    /// <summary>The lowest the user can make the block, in rows. Defaults to 1.</summary>
    public int MinH { get => (int)GetValue(MinHProperty); set => SetValue(MinHProperty, value); }

    /// <summary>The widest the user can make the block, in columns. <see langword="null"/> (the default) is the whole grid.</summary>
    public int? MaxW { get => (int?)GetValue(MaxWProperty); set => SetValue(MaxWProperty, value); }

    /// <summary>The highest the user can make the block, in rows. <see langword="null"/> (the default) has no limit.</summary>
    public int? MaxH { get => (int?)GetValue(MaxHProperty); set => SetValue(MaxHProperty, value); }

    /// <summary>A block the user cannot move or resize, and that the others flow around. Defaults to <see langword="false"/>.</summary>
    public bool Static { get => (bool)GetValue(StaticProperty); set => SetValue(StaticProperty, value); }

    /// <summary>The block, usually one of the dashboard blocks; in a layout it fills the cells of the item (its <see cref="KlyDashboardCard.Span"/> is ignored) and scrolls when it is higher.</summary>
    public View? Body { get => (View?)GetValue(BodyProperty); set => SetValue(BodyProperty, value); }

    /// <summary>The name read in the button and the announcements.</summary>
    internal string Name => string.IsNullOrWhiteSpace(Label) ? ItemId ?? string.Empty : Label;

    /// <summary>Whether the item is at the cells of a layout.</summary>
    internal bool InLayout => _scroll is not null;

    /// <summary>Whether the block hides itself (a disabled source) or is hidden by the app.</summary>
    internal bool IsBodyHidden => Body is { IsVisible: false };

    /// <summary>The grip that moves the block, for the tests.</summary>
    internal DashboardGridGrip? Grip { get; private set; }

    /// <summary>The corner that resizes the block, for the tests.</summary>
    internal DashboardGridGrip? Corner { get; private set; }

    /// <summary>The button that picks the block up, for the tests.</summary>
    internal DashboardTapArea? MoveButton => _button;

    /// <summary>Whether the grip and the button are shown, for the tests.</summary>
    internal bool ToolsShown => _tools is { IsVisible: true };

    /// <summary>Whether the block is outlined as picked up, for the tests.</summary>
    internal bool Lifted => _outline is { IsVisible: true };

    private KlyDashboardGrid? ParentGrid
    {
        get
        {
            for (var current = Parent; current is not null; current = current.Parent)
            {
                if (current is KlyDashboardGrid grid) return grid;
            }
            return null;
        }
    }

    /// <summary>The block as the layout takes it when it does not name it, with its limits.</summary>
    internal DashboardLayoutItem ToLayoutItem() => new(ItemId!, 0, 0, W, H) { MinW = MinW, MinH = MinH, MaxW = MaxW, MaxH = MaxH, Static = Static };

    /// <summary>Shows the block at the cells of a layout.</summary>
    /// <param name="editable">Whether the user can move it.</param>
    /// <param name="lifted">Whether it is picked up.</param>
    /// <param name="stepping">Whether the buttons of the grid move it, which take the place of its own.</param>
    /// <param name="rtl">Whether the grid runs from the right, which puts the corner on the left.</param>
    internal void ShowInLayout(bool editable, bool lifted, bool stepping, bool rtl)
    {
        if (_scroll is null)
        {
            // The row of a layout has a fixed height: a higher block scrolls in it, a lower one fills it.
            DashboardParts.Detach(Body);
            _scroll = new ScrollView { Content = Body };
            _root.Insert(0, _scroll);
        }
        if (editable && _tools is null) BuildTools();
        // No ZIndex for the block picked up: blocks never overlap, and MAUI on Android applies a new ZIndex by removing the view and adding it back, which cancels the drag.
        if (_tools is null) return;
        var texts = KlyDashboardTexts.Resolve();
        _button!.Description = texts.MoveBlock(Name);
        _button.Hint = texts.LayoutButtonHint;
        _tools.IsVisible = editable && !stepping;
        Corner!.IsVisible = editable;
        Corner.Content!.ScaleX = rtl ? -1 : 1;
        _outline!.IsVisible = lifted;
    }

    /// <summary>Shows the block as it is, in a grid that places it by its span.</summary>
    internal void ShowInFlow()
    {
        if (_scroll is { } scroll)
        {
            _scroll = null;
            _root.Remove(scroll);
            scroll.Content = null;
            if (Body is { } body) _root.Insert(0, body);
        }
        if (_tools is null) return;
        _tools.IsVisible = false;
        Corner!.IsVisible = false;
        _outline!.IsVisible = false;
    }

    /// <summary>Gives the focus to the button of the block.</summary>
    internal void FocusButton()
    {
        if (_button is not null && ToolsShown) DashboardParts.FocusOn(_button.Button);
    }

    private static BindableProperty Prop<T>(string name, T? defaultValue) =>
        BindableProperty.Create(name, typeof(T), typeof(KlyDashboardGridItem), defaultValue, propertyChanged: (b, _, _) => ((KlyDashboardGridItem)b).ParentGrid?.ItemChanged((KlyDashboardGridItem)b));

    private void OnBodySet(View? old, View? body)
    {
        if (old is not null)
        {
            old.PropertyChanged -= OnBodyChanged;
            if (_scroll is not null) _scroll.Content = null;
            else _root.Remove(old);
        }
        if (body is not null)
        {
            body.PropertyChanged += OnBodyChanged;
            DashboardParts.Detach(body);
            if (_scroll is not null) _scroll.Content = body;
            else _root.Insert(0, body);
        }
        ParentGrid?.Place();
    }

    // In the flow, a block that hides itself leaves no gap; in a layout its cells stay its own.
    private void OnBodyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IsVisible) && !InLayout) ParentGrid?.Place();
    }

    private void BuildTools()
    {
        _outline = new Border { StrokeThickness = 2, InputTransparent = true, IsVisible = false, BackgroundColor = Colors.Transparent };
        _outline.SetStroke(DashboardParts.PrimaryFill);
        _outline.SetRadius(KlyMauiTheme.RadiusOf(0.75));
        AutomationProperties.SetIsInAccessibleTree(_outline, false);

        _button = new DashboardTapArea(Icon(KlyIconNames.Ellipsis)) { WidthRequest = 40, HeightRequest = 40 };
        _button.Tapped += (_, _) => ParentGrid?.Toggle(this);
        Grip = new DashboardGridGrip(Icon(KlyIconNames.Drag), (status, x, y) => ParentGrid?.Pan(this, false, status, x, y));
        _tools = new Border
        {
            StrokeThickness = 1,
            Padding = 0,
            Margin = new Thickness(8),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Start,
            Content = new HorizontalStackLayout { Children = { _button, Grip } },
        };
        _tools.SetThemeColor(BackgroundColorProperty, KlyMauiTheme.Background);
        _tools.SetStroke(KlyMauiTheme.Border);
        _tools.SetRadius(KlyMauiTheme.RadiusOf(1));

        // Two lines across the corner, the usual mark of a size that can be dragged.
        var mark = new Grid { WidthRequest = 16, HeightRequest = 16, Margin = new Thickness(4), HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.End };
        foreach (var (length, offset) in new[] { (14d, 0d), (6d, 3d) })
        {
            var line = new BoxView { WidthRequest = length, HeightRequest = 1.5, Rotation = -45, TranslationX = offset, TranslationY = offset, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            line.SetThemeColor(BoxView.ColorProperty, KlyMauiTheme.TextMuted);
            mark.Add(line);
        }
        Corner = new DashboardGridGrip(mark, (status, x, y) => ParentGrid?.Pan(this, true, status, x, y)) { HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.End };

        _root.Add(_outline);
        _root.Add(Corner);
        _root.Add(_tools);
    }

    private static KlyIcon Icon(string name) => new() { Name = name, Size = KlySize.Sm, IconColor = KlyMauiTheme.TextMuted, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
}
