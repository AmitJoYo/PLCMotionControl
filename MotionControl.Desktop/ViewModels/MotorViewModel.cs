using CommunityToolkit.Mvvm.ComponentModel;
using MotionControl.Core.Models;
using System.Collections.ObjectModel;
using System.Windows.Media;

namespace MotionControl.Desktop.ViewModels
{
    public partial class MotorViewModel : ObservableObject
    {
        [ObservableProperty]
        private string _axisName = string.Empty;

        [ObservableProperty]
        private double _position;

        [ObservableProperty]
        private double _velocity;

        [ObservableProperty]
        private double _positionTarget;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateDescription))]
        [NotifyPropertyChangedFor(nameof(StatusColor))]
        private bool _error;

        [ObservableProperty]
        private int _errorID;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateDescription))]
        private string _errorMessage = string.Empty;

        [ObservableProperty]
        private bool _errorStop;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateDescription))]
        [NotifyPropertyChangedFor(nameof(StatusColor))]
        private bool _moving;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateDescription))]
        private bool _standStill;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateDescription))]
        private bool _homed;

        [ObservableProperty]
        private bool _disabled;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateDescription))]
        [NotifyPropertyChangedFor(nameof(StatusColor))]
        private bool _operational;

        [ObservableProperty]
        private int _motionState;

        [ObservableProperty]
        private double _homeOffset;

        [ObservableProperty]
        private bool _isSelected;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateDescription))]
        [NotifyPropertyChangedFor(nameof(StatusColor))]
        private bool _limitPositive;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(StateDescription))]
        [NotifyPropertyChangedFor(nameof(StatusColor))]
        private bool _limitNegative;

        [ObservableProperty]
        private ObservableCollection<string> _statusHistory = new();

        public string Header => AxisName;

        public void UpdateFromStatus(AxisStatusItem status)
        {
            AxisName = status.AxisName;
            Position = status.Position;
            Velocity = status.Velocity;
            PositionTarget = status.PositionTarget;
            Error = status.Error;
            ErrorID = status.ErrorID;
            ErrorMessage = status.ErrorMessage;
            ErrorStop = status.ErrorStop;
            Moving = status.Moving;
            StandStill = status.StandStill;
            Homed = status.Homed;
            Disabled = status.Disabled;
            Operational = status.Operational;
            MotionState = status.MotionState;
            HomeOffset = status.homeOffset;
            LimitPositive = status.LimitPositive;
            LimitNegative = status.LimitNegative;

            // Add to history
            var time = DateTime.Now.ToString("HH:mm:ss.fff");
            var state = StateDescription;
            var log = $"[{time}] Pos:{Position:F3} Vel:{Velocity:F1} State:{state}";
            if (Error) log += $" ErrID:{ErrorID}";
            
            AddToHistory(log);
        }

        private void AddToHistory(string message)
        {
            System.Windows.Application.Current.Dispatcher.Invoke(() =>
            {
                StatusHistory.Insert(0, message);
                if (StatusHistory.Count > 100) StatusHistory.RemoveAt(StatusHistory.Count - 1);
            });
        }

        public string StateDescription
        {
            get
            {
                if (Error) return $"ERROR: {ErrorMessage}";
                if (LimitPositive) return "Limit (+) Reached";
                if (LimitNegative) return "Limit (-) Reached";
                if (!Operational) return "Disabled";
                if (Moving) return "Moving";
                if (StandStill && Homed) return "Ready";
                if (!Homed) return "Not Homed";
                return "Unknown";
            }
        }

        public Brush StatusColor
        {
            get
            {
                if (Error) return Brushes.Red;
                if (LimitPositive || LimitNegative) return Brushes.Orange;
                if (Moving) return Brushes.Blue;
                if (Operational) return Brushes.Green;
                return Brushes.Gray;
            }
        }
    }
}
