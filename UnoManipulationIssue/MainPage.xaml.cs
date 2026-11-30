// <copyright file="MainPage.xaml.cs" company="Visual Software Systems Ltd.">Copyright (c) 2016, 2024 All rights reserved</copyright>
////#define IMPLEMENTWORKAROUND
namespace UnoManipulationIssue;

using System.ComponentModel;
using Microsoft.UI;
using Microsoft.UI.Xaml.Input;
using UnoManipulationIssue.ViewModels;
using Vssl.Samples.Services;
using Vssl.Samples.ViewModelInterfaces;

/// <summary>
/// The main page.
/// </summary>
public sealed partial class MainPage : Page
{
    private IDispatchOnUIThread uiDispatcher;
    private bool forceManipulationsToEnd;

    private bool isTrackingPointer;

    private bool buttonActive;

    private object stateLock = new object();

    /// <summary>
    /// Initializes a new instance of the <see cref="MainPage"/> class.
    /// </summary>
    public MainPage()
    {
        this.InitializeComponent();

        this.uiDispatcher = new UIDispatcher();
        this.uiDispatcher.Initialise();
        this.DataContext = new MainViewModel(this.uiDispatcher, this.SpritePositionCallback);
        this.VM?.PropertyChanged += this.OnViewModelPropertyChanged;
        this.VM?.StrikeComplete += () =>
        {
            lock (this.stateLock)
            {
                this.buttonActive = true;
            }
        };

        this.touchPad1.ManipulationMode = ManipulationModes.TranslateX | ManipulationModes.TranslateY;
        this.touchPad2.ManipulationMode = ManipulationModes.TranslateX | ManipulationModes.TranslateY;

        this.Loaded += (s, e) =>
        {
            this.VM?.OnLoaded();
        };
    }

    /// <summary>
    /// Gets the interface to the view model for compile time binding
    /// </summary>
    public IMainViewModel? VM => this.DataContext as IMainViewModel;

    /// <summary>
    /// The event handler called when the drawing area size changes
    /// </summary>
    /// <param name="sender">The sender</param>
    /// <param name="e">The event args</param>
    private void OnDrawingSurfaceSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width > 0 && e.NewSize.Height > 0)
        {
            this.VM?.OnDrawingSurfaceSizeChanged(e.NewSize.Width, e.NewSize.Height);
        }
    }

    /// <summary>
    /// The event handler called when the page size changes
    /// </summary>
    /// <param name="sender">The sender</param>
    /// <param name="e">The event args</param>
    private void OnPageSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize.Width > 0 && e.NewSize.Height > 0)
        {
            this.VM?.OnPageSizeChanged(e.NewSize.Width, e.NewSize.Height);
        }
    }

    private void Path_ManipulationStarted(object sender, ManipulationStartedRoutedEventArgs e)
    {
        e.Handled = true;
        this.forceManipulationsToEnd = false;
        this.VM?.TrackGestureStart(e.Position.X, e.Position.Y);
    }

    private void Path_ManipulationDelta(object sender, ManipulationDeltaRoutedEventArgs e)
    {
        if (this.forceManipulationsToEnd)
        {
            e.Complete();
            return;
        }

        e.Handled = true;
        this.VM?.TrackGesture(e.Position.X, e.Position.Y);
    }

    private void Path_ManipulationCompleted(object sender, ManipulationCompletedRoutedEventArgs e)
    {
        e.Handled = true;
        this.VM?.TrackGestureStop(e.Position.X, e.Position.Y);
    }

    /// <summary>
    /// Property changed event handler
    /// </summary>
    /// <param name="sender">The sender</param>
    /// <param name="e">The event args</param>
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "WindowSizeState" && this.VM != null)
        {
            bool transitions = false;
            VisualStateManager.GoToState(this, this.VM.WindowSizeState, transitions);
        }
    }

    private void SpritePositionCallback(double x, double y)
    {
        this.uiDispatcher.Invoke(() =>
        {
            this.symbolTranslateTransform.X = x;
            this.symbolTranslateTransform.Y = y;
        });
    }

    private void TouchPad_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        this.touchPad2.Stroke = new SolidColorBrush(Colors.Red);
        this.isTrackingPointer = true;
        var pointerPoint = e.GetCurrentPoint(this.touchPad2);
        this.VM?.TrackGestureStart(pointerPoint.Position.X, pointerPoint.Position.Y);
    }

    private void TouchPad_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        var pointerPoint = e.GetCurrentPoint(this.touchPad2);
        this.VM?.TrackGesture(pointerPoint.Position.X, pointerPoint.Position.Y);
    }

    private void TouchPad_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        this.isTrackingPointer = false;
        var pointerPoint = e.GetCurrentPoint(this.touchPad2);
        this.VM?.TrackGestureStop(pointerPoint.Position.X, pointerPoint.Position.Y);
        this.touchPad2.Stroke = new SolidColorBrush(Colors.SlateBlue);
    }

    private void ActionButton_CurrentStateChanged(object sender, VisualStateChangedEventArgs e)
    {
#if ANDROID && IMPLEMENTWORKAROUND
        this.ButtonState.Text = e.NewState.Name;

        if (this.isTrackingPointer)
        {
            switch (e.NewState.Name)
            {
                default:
                    break;
                case "PointerOver":
                case "Pressed":
                    lock (this.stateLock)
                    {
                        if (this.buttonActive)
                        {
                            this.buttonActive = false;
                            this.VM?.StrikeCommand.ExecuteAsync(null);
                        }
                    }

                    break;
            }
        }
#endif
    }
}
