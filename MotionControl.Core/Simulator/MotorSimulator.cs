using MotionControl.Core.Models;

namespace MotionControl.Core.Simulator
{
    public class MotorSimulator
    {
        private readonly string _axisName;
        private double _currentPosition;
        private double _currentVelocity;
        private double _targetPosition;
        private double _targetVelocity;
        private double _acceleration;
        private double _deceleration;
        private double _homeOffset;
        private bool _isHomed;
        private bool _isEnabled;
        private bool _isMoving;
        private bool _hasError;
        private int _errorId;
        private string _errorMessage = string.Empty;
        private bool _limitPositive;
        private bool _limitNegative;
        private const double MaxPosition = 1000.0;
        private const double MinPosition = -1000.0;
        private MotionPhase _motionPhase;

        private enum MotionPhase
        {
            Idle,
            Accelerating,
            ConstantVelocity,
            Decelerating
        }

        public MotorSimulator(string axisName)
        {
            _axisName = axisName;
            _currentPosition = 0;
            _currentVelocity = 0;
            _targetPosition = 0;
            _targetVelocity = 0;
            _acceleration = 100;
            _deceleration = 100;
            _isHomed = false;
            _isEnabled = false;
            _isMoving = false;
            _hasError = false;
            _motionPhase = MotionPhase.Idle;
        }

        public void Update(double deltaTime)
        {
            if (!_isEnabled || _hasError || !_isMoving)
            {
                // Not moving, gradually stop if there's residual velocity
                if (Math.Abs(_currentVelocity) > 0.01)
                {
                    _currentVelocity *= 0.9; // Damping
                    _currentPosition += _currentVelocity * deltaTime;
                }
                else
                {
                    _currentVelocity = 0;
                }
                return;
            }

            // Calculate distance to target
            double distanceToTarget = _targetPosition - _currentPosition;
            double directionSign = Math.Sign(distanceToTarget);
            double absDistance = Math.Abs(distanceToTarget);

            // Calculate stopping distance at current velocity
            double stoppingDistance = (_currentVelocity * _currentVelocity) / (2 * _deceleration);

            // State machine for motion phases
            switch (_motionPhase)
            {
                case MotionPhase.Idle:
                    if (absDistance > 0.001)
                    {
                        _motionPhase = MotionPhase.Accelerating;
                    }
                    break;

                case MotionPhase.Accelerating:
                    // Check if we need to start decelerating
                    if (absDistance <= stoppingDistance)
                    {
                        _motionPhase = MotionPhase.Decelerating;
                    }
                    // Check if we've reached target velocity
                    else if (Math.Abs(_currentVelocity) >= _targetVelocity)
                    {
                        _motionPhase = MotionPhase.ConstantVelocity;
                        _currentVelocity = _targetVelocity * directionSign;
                    }
                    else
                    {
                        // Accelerate
                        _currentVelocity += _acceleration * deltaTime * directionSign;
                    }
                    break;

                case MotionPhase.ConstantVelocity:
                    // Check if we need to start decelerating
                    if (absDistance <= stoppingDistance)
                    {
                        _motionPhase = MotionPhase.Decelerating;
                    }
                    // Maintain constant velocity
                    break;

                case MotionPhase.Decelerating:
                    // Decelerate
                    double velocityReduction = _deceleration * deltaTime;
                    if (Math.Abs(_currentVelocity) > velocityReduction)
                    {
                        _currentVelocity -= velocityReduction * directionSign;
                    }
                    else
                    {
                        _currentVelocity = 0;
                    }

                    // Check if we've reached the target
                    if (absDistance < 0.01 && Math.Abs(_currentVelocity) < 0.1)
                    {
                        _currentPosition = _targetPosition;
                        _currentVelocity = 0;
                        _isMoving = false;
                        _motionPhase = MotionPhase.Idle;
                    }
                    break;
            }

            // Update position based on velocity
            if (_isMoving)
            {
                _currentPosition += _currentVelocity * deltaTime;

                // Check limits
                if (_currentPosition >= MaxPosition)
                {
                    _currentPosition = MaxPosition;
                    _limitPositive = true;
                    _isMoving = false;
                    _currentVelocity = 0;
                    _motionPhase = MotionPhase.Idle;
                    // TriggerError(2001, "Positive Limit Reached"); // Optional: treat as error
                }
                else if (_currentPosition <= MinPosition)
                {
                    _currentPosition = MinPosition;
                    _limitNegative = true;
                    _isMoving = false;
                    _currentVelocity = 0;
                    _motionPhase = MotionPhase.Idle;
                    // TriggerError(2002, "Negative Limit Reached"); // Optional: treat as error
                }
                else
                {
                    _limitPositive = false;
                    _limitNegative = false;
                }

                // Safety check: don't overshoot target
                if (_isMoving && ((directionSign > 0 && _currentPosition > _targetPosition) ||
                    (directionSign < 0 && _currentPosition < _targetPosition)))
                {
                    _currentPosition = _targetPosition;
                    _currentVelocity = 0;
                    _isMoving = false;
                    _motionPhase = MotionPhase.Idle;
                }
            }
        }

        public void MoveAbsolute(double position, double velocity, double acceleration, double deceleration)
        {
            if (!_isEnabled)
            {
                TriggerError(1001, "Motor not enabled");
                return;
            }

            if (!_isHomed)
            {
                TriggerError(1002, "Motor not homed");
                return;
            }

            // Check if target is beyond limits (soft limit check)
            if (position > MaxPosition || position < MinPosition)
            {
                TriggerError(1003, "Target position out of limits");
                return;
            }

            // Clear limit flags if moving away
            if ((_limitPositive && position < _currentPosition) || 
                (_limitNegative && position > _currentPosition))
            {
                _limitPositive = false;
                _limitNegative = false;
            }
            else if (_limitPositive || _limitNegative)
            {
                // Cannot move further into limit
                return;
            }

            _targetPosition = position;
            _targetVelocity = Math.Abs(velocity);
            _acceleration = acceleration;
            _deceleration = deceleration;
            _isMoving = true;
            _motionPhase = MotionPhase.Accelerating;
        }

        public void MoveRelative(double distance, double velocity, double acceleration, double deceleration)
        {
            if (!_isEnabled)
            {
                TriggerError(1001, "Motor not enabled");
                return;
            }

            if (!_isHomed)
            {
                TriggerError(1002, "Motor not homed");
                return;
            }

            double target = _currentPosition + distance;
             // Check if target is beyond limits (soft limit check)
            if (target > MaxPosition || target < MinPosition)
            {
                TriggerError(1003, "Target position out of limits");
                return;
            }

            // Clear limit flags if moving away
            if ((_limitPositive && distance < 0) || 
                (_limitNegative && distance > 0))
            {
                _limitPositive = false;
                _limitNegative = false;
            }
             else if (_limitPositive || _limitNegative)
            {
                // Cannot move further into limit
                return;
            }

            _targetPosition = target;
            _targetVelocity = Math.Abs(velocity);
            _acceleration = acceleration;
            _deceleration = deceleration;
            _isMoving = true;
            _motionPhase = MotionPhase.Accelerating;
        }

        public void Home(double homePosition)
        {
            if (!_isEnabled)
            {
                TriggerError(1001, "Motor not enabled for homing");
                return;
            }

            _currentPosition = homePosition;
            _targetPosition = homePosition;
            _currentVelocity = 0;
            _homeOffset = homePosition;
            _isHomed = true;
            _isMoving = false;
            _motionPhase = MotionPhase.Idle;
            _limitPositive = false;
            _limitNegative = false;
            ClearError();
        }

        public void Enable()
        {
            _isEnabled = true;
            ClearError();
        }

        public void Disable()
        {
            _isEnabled = false;
            _isMoving = false;
            _currentVelocity = 0;
            _motionPhase = MotionPhase.Idle;
        }

        public void Stop()
        {
            _targetPosition = _currentPosition;
            _isMoving = false;
            _currentVelocity = 0;
            _motionPhase = MotionPhase.Idle;
        }

        public void Reset()
        {
            ClearError();
        }

        private void TriggerError(int errorId, string errorMessage)
        {
            _hasError = true;
            _errorId = errorId;
            _errorMessage = errorMessage;
            _isMoving = false;
            _currentVelocity = 0;
            _motionPhase = MotionPhase.Idle;
        }

        private void ClearError()
        {
            _hasError = false;
            _errorId = 0;
            _errorMessage = string.Empty;
        }

        public AxisStatusItem GetStatus()
        {
            return new AxisStatusItem
            {
                AxisName = _axisName,
                Position = Math.Round(_currentPosition, 3),
                Velocity = Math.Round(_currentVelocity, 2),
                PositionTarget = _targetPosition,
                Moving = _isMoving,
                StandStill = !_isMoving && Math.Abs(_currentVelocity) < 0.01,
                Homed = _isHomed,
                Disabled = !_isEnabled,
                Operational = _isEnabled,
                Error = _hasError,
                ErrorID = _errorId,
                ErrorMessage = _errorMessage,
                ErrorStop = _hasError,
                MotionState = GetMotionState(),
                homeOffset = _homeOffset,
                LimitPositive = _limitPositive,
                LimitNegative = _limitNegative
            };
        }

        private int GetMotionState()
        {
            if (_hasError) return 99; // Error state
            if (!_isEnabled) return 0; // Disabled
            if (!_isHomed) return 1; // Not homed
            if (_isMoving) return 3; // Moving
            return 2; // Standstill (ready)
        }
    }
}
