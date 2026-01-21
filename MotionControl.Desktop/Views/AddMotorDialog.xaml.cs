using System.Windows;

namespace MotionControl.Desktop.Views
{
    public partial class AddMotorDialog : Window
    {
        public string AxisName { get; private set; } = string.Empty;
        public string Description { get; private set; } = string.Empty;

        public AddMotorDialog()
        {
            InitializeComponent();
            AxisNameTextBox.Focus();
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            AxisName = AxisNameTextBox.Text.Trim();
            Description = DescriptionTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(AxisName))
            {
                MessageBox.Show("Please enter an axis name.", "Validation", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                AxisNameTextBox.Focus();
                return;
            }

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
