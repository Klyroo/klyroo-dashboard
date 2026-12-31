namespace Klyroo.Dashboard.Maui;

/// <summary>The buttons of the block that is picked up in an editable <see cref="KlyDashboardGrid"/>: one cell each way, one column or row more or less, Done and Cancel. They do with taps, a keyboard or a screen reader what the drag does.</summary>
internal sealed class DashboardGridSteps : Border
{
    private readonly KlyButton[] _buttons;

    public DashboardGridSteps(KlyDashboardGrid grid)
    {
        Padding = 4;
        StrokeThickness = 1;
        VerticalOptions = LayoutOptions.Start;
        ZIndex = 10;
        this.SetThemeColor(BackgroundColorProperty, KlyMauiTheme.Background);
        this.SetStroke(KlyMauiTheme.Border);
        this.SetRadius(KlyMauiTheme.RadiusOf(1));

        MoveLeft = Step("←", () => grid.MoveStep(-1, 0));
        MoveRight = Step("→", () => grid.MoveStep(1, 0));
        MoveUp = Step("↑", () => grid.MoveStep(0, -1));
        MoveDown = Step("↓", () => grid.MoveStep(0, 1));
        Narrower = Step("⇤", () => grid.ResizeStep(-1, 0));
        Wider = Step("⇥", () => grid.ResizeStep(1, 0));
        Shorter = Step("⤒", () => grid.ResizeStep(0, -1));
        Taller = Step("⤓", () => grid.ResizeStep(0, 1));
        Done = Step(null, () => grid.EndSteps(cancel: false));
        Cancel = Step(null, () => grid.EndSteps(cancel: true));
        _buttons = [MoveLeft, MoveRight, MoveUp, MoveDown, Narrower, Wider, Shorter, Taller, Done, Cancel];

        var row = new FlexLayout { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap, AlignItems = Microsoft.Maui.Layouts.FlexAlignItems.Center };
        foreach (var button in _buttons) row.Add(button);
        Content = row;
        IsVisible = false;
    }

    public KlyButton MoveLeft { get; }
    public KlyButton MoveRight { get; }
    public KlyButton MoveUp { get; }
    public KlyButton MoveDown { get; }
    public KlyButton Narrower { get; }
    public KlyButton Wider { get; }
    public KlyButton Shorter { get; }
    public KlyButton Taller { get; }
    public KlyButton Done { get; }
    public KlyButton Cancel { get; }

    /// <summary>Shows the buttons, with the texts of the current culture.</summary>
    public void Show(DashboardTexts texts)
    {
        string[] names = [texts.MoveLeft, texts.MoveRight, texts.MoveUp, texts.MoveDown, texts.Narrower, texts.Wider, texts.Shorter, texts.Taller, texts.DoneMoving, texts.CancelMoving];
        for (var i = 0; i < _buttons.Length; i++) SemanticProperties.SetDescription(_buttons[i], names[i]);
        Done.Text = texts.DoneMoving;
        Cancel.Text = texts.CancelMoving;
        IsVisible = true;
    }

    /// <summary>Hides the buttons.</summary>
    public void Hide() => IsVisible = false;

    /// <summary>Gives the focus to the first button.</summary>
    public void FocusFirst() => DashboardParts.FocusOn(MoveLeft);

    private static KlyButton Step(string? glyph, Action act)
    {
        var button = new KlyButton { Text = glyph, Variant = KlyButtonVariant.Ghost, Color = KlyColor.Neutral, Size = KlySize.Sm, MinimumHeightRequest = 40, MinimumWidthRequest = 40 };
        button.Clicked += (_, _) => act();
        return button;
    }
}
