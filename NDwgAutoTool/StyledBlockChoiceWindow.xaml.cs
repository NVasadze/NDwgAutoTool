using NDwgAutoTool.Helpers;
using System.Windows;
using System.Windows.Controls;

namespace NDwgAutoTool
{
    public partial class StyledBlockChoiceWindow : Window
    {
        public List<string> SelectedBlockFiles { get; private set; } = new List<string>();

        public StyledBlockChoiceWindow(IEnumerable<string> blockFiles, Window? owner = null)
        {
            InitializeComponent();

            if (owner != null)
                Owner = owner;

            foreach (string blockFile in blockFiles.OrderBy(x => x))
            {
                BlockListPanel.Children.Add(new CheckBox
                {
                    Content = blockFile,
                    Margin = new Thickness(0, 0, 0, 8),
                    FontSize = 16,
                    Foreground = System.Windows.Media.Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center
                });
            }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            SelectedBlockFiles = BlockListPanel.Children
                .OfType<CheckBox>()
                .Where(cb => cb.IsChecked == true)
                .Select(cb => cb.Content?.ToString() ?? "")
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .ToList();

            DialogResult = true;
            Close();
        }

        private void NoButton_Click(object sender, RoutedEventArgs e)
        {
            SelectedBlockFiles = new List<string>();
            DialogResult = true;
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            SelectedBlockFiles = new List<string>();
            DialogResult = false;
            Close();
        }

        public static List<string> ShowChoice(IEnumerable<string> blockFiles, Window? owner = null)
        {
            var popup = new StyledBlockChoiceWindow(blockFiles, owner);
            return popup.ShowDialog() == true ? popup.SelectedBlockFiles : new List<string>();
        }

        private void WindowDragArea_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ButtonState == System.Windows.Input.MouseButtonState.Pressed)
                WindowMoveResizeHelper.Move(this);
        }
    }
}
