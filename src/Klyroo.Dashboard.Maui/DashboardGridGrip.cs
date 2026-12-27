namespace Klyroo.Dashboard.Maui;

/// <summary>
/// A part of a block of an editable grid that is dragged: the grip that moves it or the corner that resizes it. A screen reader skips it, since the button of the block does the same.
/// On Android it keeps the drag from the scrolling views around it, which would take a vertical drag over and never report its end.
/// </summary>
internal sealed class DashboardGridGrip : ContentView
{
    private readonly Action<GestureStatus, double, double> _pan;
    private bool _started;
#if ANDROID
    private Android.Views.View? _hooked;
#endif

    public DashboardGridGrip(View content, Action<GestureStatus, double, double> pan)
    {
        _pan = pan;
        WidthRequest = HeightRequest = 40;
        BackgroundColor = Colors.Transparent;
        content.InputTransparent = true;
        Content = content;
        AutomationProperties.SetIsInAccessibleTree(this, false);

        var recognizer = new PanGestureRecognizer();
        recognizer.PanUpdated += (_, e) => SendPan(e.StatusType, e.TotalX, e.TotalY);
        GestureRecognizers.Add(recognizer);
#if ANDROID
        HandlerChanged += (_, _) => Hook();
#endif
    }

    /// <summary>Drags the part, as the gesture does.</summary>
    internal void SendPan(GestureStatus status, double totalX = 0, double totalY = 0)
    {
        // After a touch the system took away, MAUI on Android goes on with the next drag without saying that it started.
        if (status == GestureStatus.Running && !_started) _pan(GestureStatus.Started, 0, 0);
        _started = status is GestureStatus.Started or GestureStatus.Running;
        _pan(status, totalX, totalY);
    }

#if ANDROID
    private void Hook()
    {
        if (_hooked is not null) _hooked.Touch -= OnTouch;
        _hooked = Handler?.PlatformView as Android.Views.View;
        if (_hooked is not null) _hooked.Touch += OnTouch;
    }

    // Leaves e.Handled as the gesture recognizer of MAUI, which listens to the same event, sets it.
    private void OnTouch(object? sender, Android.Views.View.TouchEventArgs e)
    {
        switch (e.Event?.ActionMasked)
        {
            case Android.Views.MotionEventActions.Down:
                _hooked?.Parent?.RequestDisallowInterceptTouchEvent(true);
                break;
            case Android.Views.MotionEventActions.Cancel:
                // MAUI reports no end for a touch the system took away.
                SendPan(GestureStatus.Canceled);
                break;
        }
    }
#endif
}
