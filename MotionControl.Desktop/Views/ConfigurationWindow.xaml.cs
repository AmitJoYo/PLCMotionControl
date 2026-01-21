using MotionControl.Core.Services;
using Newtonsoft.Json;
using System.IO;
using System.Windows;

namespace MotionControl.Desktop.Views
{
    public partial class ConfigurationWindow : Window
    {
        private readonly MotionServiceController _motionService;

        public ConfigurationWindow(MotionServiceController motionService)
        {
            InitializeComponent();
            _motionService = motionService;
            LoadConfiguration();
        }

        private void LoadConfiguration()
        {
            try
            {
                var config = _motionService.GetConfiguration();
                if (config != null)
                {
                    var json = JsonConvert.SerializeObject(config.Modules, Formatting.Indented);
                    ConfigTextBox.Text = json;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading configuration: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var json = ConfigTextBox.Text;
                
                // Validate JSON
                var config = JsonConvert.DeserializeObject<object>(json);
                if (config == null)
                {
                    MessageBox.Show("Invalid JSON format", "Validation Error", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Save to file
                var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, 
                    "Configuration", "SupportedModules.json");
                
                var directory = Path.GetDirectoryName(configPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                await File.WriteAllTextAsync(configPath, json);

                MessageBox.Show("Configuration saved successfully. Please restart the application for changes to take effect.", 
                    "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                
                DialogResult = true;
                Close();
            }
            catch (JsonException jex)
            {
                MessageBox.Show($"Invalid JSON: {jex.Message}", "JSON Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving configuration: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
