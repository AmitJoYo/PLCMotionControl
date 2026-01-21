using MotionControl.Core.Models;
using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;

namespace MotionControl.Desktop.Views
{
    public partial class MotorsConfigWindow : Window
    {
        private ObservableCollection<MotorConfigItem> _motors;
        private readonly string _configPath;

        public MotorsConfigWindow()
        {
            InitializeComponent();
            _configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Configuration", "Motors.json");
            _motors = new ObservableCollection<MotorConfigItem>();
            LoadConfiguration();
            MotorsDataGrid.ItemsSource = _motors;
        }

        private void LoadConfiguration()
        {
            try
            {
                if (File.Exists(_configPath))
                {
                    var json = File.ReadAllText(_configPath);
                    var config = JsonConvert.DeserializeObject<MotorsConfig>(json);
                    
                    SimulationModeCheckBox.IsChecked = config?.SimulationMode ?? true;

                    if (config?.Motors != null)
                    {
                        foreach (var motor in config.Motors)
                        {
                            _motors.Add(motor);
                        }
                    }
                }
                else
                {
                    // Load defaults
                    SimulationModeCheckBox.IsChecked = true;
                    _motors.Add(new MotorConfigItem { AxisName = "Axis1", Description = "X-Axis Motor", Enabled = true });
                    _motors.Add(new MotorConfigItem { AxisName = "Axis2", Description = "Y-Axis Motor", Enabled = true });
                    _motors.Add(new MotorConfigItem { AxisName = "Axis3", Description = "Z-Axis Motor", Enabled = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading motors configuration: {ex.Message}", "Error", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddMotorButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AddMotorDialog();
            if (dialog.ShowDialog() == true)
            {
                var newMotor = new MotorConfigItem
                {
                    AxisName = dialog.AxisName,
                    Description = dialog.Description,
                    Enabled = true
                };

                // Check for duplicate axis name
                if (_motors.Any(m => m.AxisName == newMotor.AxisName))
                {
                    MessageBox.Show($"Motor '{newMotor.AxisName}' already exists!", "Duplicate", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _motors.Add(newMotor);
            }
        }

        private void RemoveMotorButton_Click(object sender, RoutedEventArgs e)
        {
            if (MotorsDataGrid.SelectedItem is MotorConfigItem selected)
            {
                var result = MessageBox.Show(
                    $"Remove motor '{selected.AxisName}'?", 
                    "Confirm", 
                    MessageBoxButton.YesNo, 
                    MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    _motors.Remove(selected);
                }
            }
            else
            {
                MessageBox.Show("Please select a motor to remove.", "No Selection", 
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var config = new MotorsConfig
                {
                    SimulationMode = SimulationModeCheckBox.IsChecked ?? true,
                    Motors = _motors.ToList()
                };

                var directory = Path.GetDirectoryName(_configPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonConvert.SerializeObject(config, Formatting.Indented);
                File.WriteAllText(_configPath, json);

                var result = MessageBox.Show(
                    "Motors configuration saved successfully!\n\n" +
                    "The application needs to restart for changes to take effect.\n\n" +
                    "Restart now?", 
                    "Success", 
                    MessageBoxButton.YesNo, 
                    MessageBoxImage.Information);
                
                if (result == MessageBoxResult.Yes)
                {
                    // Restart application
                    System.Diagnostics.Process.Start(
                        System.Diagnostics.Process.GetCurrentProcess().MainModule!.FileName!);
                    Application.Current.Shutdown();
                }
                
                DialogResult = true;
                Close();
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
