using ShippoTracker.ViewModels;
using Windows.UI.Xaml.Controls;

namespace ShippoTracker
{
    /// <summary>
    /// Main page of the ShippoTracker app.
    /// </summary>
    public sealed partial class MainPage : Page
    {
        public TrackingViewModel ViewModel { get; } = new TrackingViewModel();

        public MainPage()
        {
            this.InitializeComponent();
            this.DataContext = ViewModel;
        }
    }
}
