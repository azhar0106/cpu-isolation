using System.Windows;

using CommunityToolkit.Mvvm.ComponentModel;

namespace CpuIsolation.DesktopApp.Dialogs;

public enum DialogResultKind
{
    Primary,
    Secondary
}

public partial class DialogWindow : Window
{
    public DialogResultKind Result { get; private set; } = DialogResultKind.Secondary;

    public DialogWindow(
        string title,
        string message,
        string primaryButtonText,
        string? secondaryButtonText = null)
        : this(title, message, details: null, primaryButtonText, secondaryButtonText)
    {
    }

    public DialogWindow(
        string title,
        string message,
        string? details,
        string primaryButtonText,
        string? secondaryButtonText = null)
    {
        InitializeComponent();

        DialogViewModel vm = new()
        {
            TitleText = title,
            MessageText = message,
            DetailsText = details ?? string.Empty,
            IsDetailsVisible = string.IsNullOrWhiteSpace(details)
                ? Visibility.Collapsed
                : Visibility.Visible,
            PrimaryButtonText = primaryButtonText,
            SecondaryButtonText = secondaryButtonText ?? string.Empty,
            IsSecondaryVisible = string.IsNullOrWhiteSpace(secondaryButtonText)
                ? Visibility.Collapsed
                : Visibility.Visible
        };

        DataContext = vm;
    }

    private void Primary_Click(object sender, RoutedEventArgs e)
    {
        Result = DialogResultKind.Primary;
        DialogResult = true;
        Close();
    }

    private void Secondary_Click(object sender, RoutedEventArgs e)
    {
        Result = DialogResultKind.Secondary;
        DialogResult = false;
        Close();
    }

    private sealed class DialogViewModel : ObservableObject
    {
        private string _titleText = string.Empty;
        private string _messageText = string.Empty;
        private string _detailsText = string.Empty;
        private Visibility _isDetailsVisible = Visibility.Collapsed;
        private string _primaryButtonText = "OK";
        private string _secondaryButtonText = string.Empty;
        private Visibility _isSecondaryVisible = Visibility.Collapsed;

        public string TitleText
        {
            get => _titleText;
            set
            {
                _titleText = value;
                OnPropertyChanged();
            }
        }

        public string MessageText
        {
            get => _messageText;
            set
            {
                _messageText = value;
                OnPropertyChanged();
            }
        }

        public string DetailsText
        {
            get => _detailsText;
            set
            {
                _detailsText = value;
                OnPropertyChanged();
            }
        }

        public Visibility IsDetailsVisible
        {
            get => _isDetailsVisible;
            set
            {
                _isDetailsVisible = value;
                OnPropertyChanged();
            }
        }

        public string PrimaryButtonText
        {
            get => _primaryButtonText;
            set
            {
                _primaryButtonText = value;
                OnPropertyChanged();
            }
        }

        public string SecondaryButtonText
        {
            get => _secondaryButtonText;
            set
            {
                _secondaryButtonText = value;
                OnPropertyChanged();
            }
        }

        public Visibility IsSecondaryVisible
        {
            get => _isSecondaryVisible;
            set
            {
                _isSecondaryVisible = value;
                OnPropertyChanged();
            }
        }
    }
}