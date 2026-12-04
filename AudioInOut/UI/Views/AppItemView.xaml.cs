using AudioInOut.Extensions;
using AudioInOut.UI.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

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
            DragDrop.DoDragDrop(this, new DataObject(DeviceView.AppDragFormat, App), DragDropEffects.Move);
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
