using System.Windows;

namespace NDwgAutoTool
{
    public partial class StyledTextListWindow : Window
    {
        public StyledTextListWindow(string title, string message, string details, Window? owner = null)
        {
            InitializeComponent();

            TitleTextBlock.Text = title;
            QuestionTextBlock.Text = message;
            DetailsTextBox.Text = details ?? "";

            if (owner != null)
                Owner = owner;
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(DetailsTextBox.Text))
                Clipboard.SetText(DetailsTextBox.Text);
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        public static void ShowTextList(string title, string message, string details, Window? owner = null)
        {
            var popup = new StyledTextListWindow(title, message, details, owner);
            popup.ShowDialog();
        }
    }
}