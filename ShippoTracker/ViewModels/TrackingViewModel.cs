using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using ShippoTracker.Models;
using ShippoTracker.Services;
using Windows.UI;
using Windows.UI.Xaml.Media;

namespace ShippoTracker.ViewModels
{
    /// <summary>
    /// ViewModel for the main tracking page. Implements INotifyPropertyChanged
    /// so the UI automatically reflects data changes.
    /// </summary>
    public class TrackingViewModel : INotifyPropertyChanged
    {
        private readonly ShippoService _shippoService = new ShippoService();

        public event PropertyChangedEventHandler PropertyChanged;

        // ──────────────────────────────────────────────
        // Input properties
        // ──────────────────────────────────────────────

        private string _trackingNumber = string.Empty;
        public string TrackingNumber
        {
            get => _trackingNumber;
            set { _trackingNumber = value; OnPropertyChanged(); }
        }

        private string _selectedCarrier = "fedex";
        public string SelectedCarrier
        {
            get => _selectedCarrier;
            set { _selectedCarrier = value; OnPropertyChanged(); }
        }

        // ──────────────────────────────────────────────
        // State properties
        // ──────────────────────────────────────────────

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            private set { _isLoading = value; OnPropertyChanged(); }
        }

        private bool _hasError;
        public bool HasError
        {
            get => _hasError;
            private set { _hasError = value; OnPropertyChanged(); }
        }

        private string _errorMessage = string.Empty;
        public string ErrorMessage
        {
            get => _errorMessage;
            private set { _errorMessage = value; OnPropertyChanged(); }
        }

        private bool _hasResult;
        public bool HasResult
        {
            get => _hasResult;
            private set { _hasResult = value; OnPropertyChanged(); }
        }

        // ──────────────────────────────────────────────
        // Result properties
        // ──────────────────────────────────────────────

        private TrackingInfo _trackingInfo;
        public TrackingInfo TrackingInfo
        {
            get => _trackingInfo;
            private set { _trackingInfo = value; OnPropertyChanged(); }
        }

        private ObservableCollection<TrackingEvent> _trackingEvents = new ObservableCollection<TrackingEvent>();
        public ObservableCollection<TrackingEvent> TrackingEvents
        {
            get => _trackingEvents;
            private set { _trackingEvents = value; OnPropertyChanged(); }
        }

        private SolidColorBrush _statusColor = new SolidColorBrush(Colors.Gray);
        public SolidColorBrush StatusColor
        {
            get => _statusColor;
            private set { _statusColor = value; OnPropertyChanged(); }
        }

        // ──────────────────────────────────────────────
        // Commands
        // ──────────────────────────────────────────────

        public ICommand TrackCommand { get; }

        public TrackingViewModel()
        {
            TrackCommand = new RelayCommand(async () => await TrackPackageAsync(), CanTrack);
        }

        private bool CanTrack()
        {
            return !IsLoading
                && !string.IsNullOrWhiteSpace(TrackingNumber)
                && !string.IsNullOrWhiteSpace(SelectedCarrier);
        }

        private async System.Threading.Tasks.Task TrackPackageAsync()
        {
            IsLoading = true;
            HasError = false;
            HasResult = false;
            ErrorMessage = string.Empty;

            try
            {
                TrackingInfo result = await _shippoService.GetTrackingInfoAsync(
                    SelectedCarrier, TrackingNumber.Trim());

                TrackingInfo = result;
                StatusColor = GetStatusColor(result.Status);

                TrackingEvents.Clear();
                if (result.Events != null)
                {
                    foreach (TrackingEvent evt in result.Events)
                    {
                        TrackingEvents.Add(evt);
                    }
                }

                HasResult = true;
            }
            catch (HttpRequestException ex)
            {
                ErrorMessage = ex.Message;
                HasError = true;
            }
            catch (Exception)
            {
                ErrorMessage = "An unexpected error occurred. Please check your internet connection and try again.";
                HasError = true;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private SolidColorBrush GetStatusColor(string status)
        {
            if (status == null) return new SolidColorBrush(Colors.Gray);

            switch (status.ToUpperInvariant())
            {
                case "DELIVERED":
                    return new SolidColorBrush(Color.FromArgb(255, 16, 124, 16));   // Green
                case "TRANSIT":
                case "IN_TRANSIT":
                    return new SolidColorBrush(Color.FromArgb(255, 0, 120, 212));   // Blue
                case "OUT_FOR_DELIVERY":
                    return new SolidColorBrush(Color.FromArgb(255, 255, 140, 0));   // Orange
                case "FAILURE":
                case "ERROR":
                case "RETURNED":
                    return new SolidColorBrush(Color.FromArgb(255, 196, 43, 28));   // Red
                case "PRE_TRANSIT":
                    return new SolidColorBrush(Color.FromArgb(255, 96, 94, 92));    // Gray
                default:
                    return new SolidColorBrush(Colors.Gray);
            }
        }

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// A simple ICommand implementation that wraps an async action.
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Func<System.Threading.Tasks.Task> _execute;
        private readonly Func<bool> _canExecute;

        public event EventHandler CanExecuteChanged;

        public RelayCommand(Func<System.Threading.Tasks.Task> execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public bool CanExecute(object parameter) => _canExecute?.Invoke() ?? true;

        public async void Execute(object parameter)
        {
            await _execute();
        }

        public void RaiseCanExecuteChanged()
        {
            CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
