using AudioInOut.Extensions;
using AudioInOut.Interop;
using AudioInOut.UI.ViewModels;
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AudioInOut.UI.Views
{
    public partial class AppItemView : UserControl
    {
        private IAppItemViewModel App => (IAppItemViewModel)DataContext;

        public AppItemView()
        {
            InitializeComponent();

            PreviewMouseRightButtonUp += (_, __) => OpenPopup();
            AddHandler(PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(OnDragMouseDown), true);
            PreviewMouseMove += OnDragMouseMove;
            PreviewMouseLeftButtonUp += (_, __) => _dragStart = null;
            Loaded += (_, __) =>
            {
                var container = this.FindVisualParent<ListViewItem>();
                if (container != null)
                {
                    container.PreviewKeyDown += OnPreviewKeyDown;
                }
            };
        }

        private Point? _dragStart;

        // Sliders keep their own drag; everything else on the row (icon, name, background) starts an app drag.
        private void OnDragMouseDown(object sender, MouseButtonEventArgs e)
        {
            _dragStart = IsInsideSlider(e.OriginalSource as DependencyObject) ? (Point?)null : e.GetPosition(this);
        }

        private void OnDragMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragStart == null || e.LeftButton != MouseButtonState.Pressed || App == null || !App.IsMovable || App.IsExpanded)
            {
                return;
            }

            var delta = e.GetPosition(this) - _dragStart.Value;
            if (System.Math.Abs(delta.X) < SystemParameters.MinimumHorizontalDragDistance &&
                System.Math.Abs(delta.Y) < SystemParameters.MinimumVerticalDragDistance)
            {
                return;
            }

            _dragStart = null;

            // The OLE drag loop draws no picture, so a small click-through window with the app icon follows the cursor.
            var ghost = new DragGhost(IconRoot);
            GiveFeedbackEventHandler onFeedback = (_, __) => ghost.MoveToCursor();
            GiveFeedback += onFeedback;
            try
            {
                ghost.Show();
                ghost.MoveToCursor();
                DragDrop.DoDragDrop(this, new DataObject(DeviceView.AppDragFormat, App), DragDropEffects.Move);
            }
            finally
            {
                GiveFeedback -= onFeedback;
                ghost.Close();
            }
        }

        private sealed class DragGhost : Window
        {
            private const int WS_EX_TRANSPARENT = 0x00000020;
            private const int WS_EX_NOACTIVATE = 0x08000000;
            private const int CursorOffset = 16;

            [DllImport("user32.dll")]
            [return: MarshalAs(UnmanagedType.Bool)]
            private static extern bool GetCursorPos(out User32.POINT point);

            public DragGhost(FrameworkElement source)
            {
                var dpi = VisualTreeHelper.GetDpi(source);
                var bitmap = new RenderTargetBitmap(
                    (int)Math.Ceiling(source.ActualWidth * dpi.DpiScaleX),
                    (int)Math.Ceiling(source.ActualHeight * dpi.DpiScaleY),
                    dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
                var visual = new DrawingVisual();
                using (var context = visual.RenderOpen())
                {
                    context.DrawRectangle(new VisualBrush(source), null, new Rect(0, 0, source.ActualWidth, source.ActualHeight));
                }
                bitmap.Render(visual);

                WindowStyle = WindowStyle.None;
                AllowsTransparency = true;
                Background = Brushes.Transparent;
                ResizeMode = ResizeMode.NoResize;
                ShowInTaskbar = false;
                ShowActivated = false;
                Topmost = true;
                Opacity = 0.85;
                SizeToContent = SizeToContent.WidthAndHeight;
                Content = new Image { Source = bitmap, Stretch = Stretch.None };

                // Click-through and non-activating, so the flyout does not lose focus and drops reach the device below.
                SourceInitialized += (_, __) => this.ApplyExtendedWindowStyle(User32.WS_EX_TOOLWINDOW | WS_EX_TRANSPARENT | WS_EX_NOACTIVATE);
            }

            public void MoveToCursor()
            {
                if (GetCursorPos(out var point))
                {
                    User32.SetWindowPos(this.GetHandle(), IntPtr.Zero, point.x + CursorOffset, point.y + CursorOffset, 0, 0,
                        User32.WindowPosFlags.SWP_NOSIZE | User32.WindowPosFlags.SWP_NOZORDER | User32.WindowPosFlags.SWP_NOACTIVATE);
                }
            }
        }

        private static bool IsInsideSlider(DependencyObject source)
        {
            while (source != null)
            {
                if (source is Slider) return true;
                source = (source is System.Windows.Media.Visual || source is System.Windows.Media.Media3D.Visual3D)
                    ? System.Windows.Media.VisualTreeHelper.GetParent(source)
                    : LogicalTreeHelper.GetParent(source);
            }
            return false;
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.M:
                case Key.OemPeriod:
                    App.IsMuted = !App.IsMuted;
                    e.Handled = true;
                    break;
                case Key.Right:
                case Key.OemPlus:
                    App.Volume++;
                    e.Handled = true;
                    break;
                case Key.Left:
                case Key.OemMinus:
                    App.Volume--;
                    e.Handled = true;
                    break;
                case Key.Space:
                    OpenPopup();
                    e.Handled = true;
                    break;
            }
        }

        private void OpenPopup()
        {
            var viewModel = Window.GetWindow(this).DataContext as IPopupHostViewModel;
            if (viewModel != null && App != null && !App.IsExpanded)
            {
                viewModel.OpenPopup(App, this);
            }
        }
    }
}
