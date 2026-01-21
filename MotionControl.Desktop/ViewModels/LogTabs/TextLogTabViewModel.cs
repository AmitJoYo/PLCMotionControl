using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Windows;

namespace MotionControl.Desktop.ViewModels.LogTabs
{
    public partial class TextLogTabViewModel : LogTabBaseViewModel
    {
        [ObservableProperty]
        private string _text = string.Empty;

        [ObservableProperty]
        private bool _autoScroll = true;

        [ObservableProperty]
        private int _messageCount = 0;

        private readonly object _lock = new object();
        private readonly int _maxLines;

        public TextLogTabViewModel(string header, int maxLines = 1000)
        {
            Header = header;
            _maxLines = maxLines;
        }

        public void AppendText(string newText)
        {
            lock (_lock)
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    Text += newText;
                    MessageCount++;

                    // Trim if too many lines
                    // Simple length check to avoid heavy splitting every time
                    if (Text.Length > _maxLines * 100) 
                    {
                        var lines = Text.Split('\n');
                        if (lines.Length > _maxLines)
                        {
                            Text = string.Join("\n", lines.Skip(lines.Length - _maxLines));
                        }
                    }
                });
            }
        }

        [RelayCommand]
        public void Clear()
        {
            lock (_lock)
            {
                Text = "";
                MessageCount = 0;
            }
        }
    }
}
