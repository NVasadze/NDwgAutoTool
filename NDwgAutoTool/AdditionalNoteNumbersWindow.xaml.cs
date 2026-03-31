using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace NDwgAutoTool
{
    public partial class AdditionalNoteNumbersWindow : Window
    {
        public List<string> Numbers { get; private set; } = new List<string>();
        public bool WasSkipped { get; private set; }

        public AdditionalNoteNumbersWindow(Window? owner = null)
        {
            InitializeComponent();

            if (owner != null)
                Owner = owner;

            Loaded += (_, __) =>
            {
                InputTextBox.Focus();
                InputTextBox.SelectAll();
            };
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            Numbers = ParseNumbers(InputTextBox.Text);
            WasSkipped = false;
            DialogResult = true;
            Close();
        }

        private void SkipButton_Click(object sender, RoutedEventArgs e)
        {
            Numbers = new List<string>();
            WasSkipped = true;
            DialogResult = true;
            Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Numbers = new List<string>();
            WasSkipped = true;
            DialogResult = false;
            Close();
        }

        private static List<string> ParseNumbers(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return new List<string>();

            return text
                .Split(',', System.StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim())
                .Where(x => int.TryParse(x, out _))
                .Distinct()
                .ToList();
        }

        public static List<string> ShowDialogAndGetNumbers(Window? owner = null)
        {
            var popup = new AdditionalNoteNumbersWindow(owner);
            bool? result = popup.ShowDialog();

            if (result == true)
                return popup.Numbers;

            return new List<string>();
        }
    }
}