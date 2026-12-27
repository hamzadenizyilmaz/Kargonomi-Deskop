using System.Windows;
using System.Windows.Media;
using KargonomiDesktop.Errors;

namespace KargonomiDesktop.Shell;

internal sealed partial class ApiKeyWindow : Window, IDisposable
{
    private readonly Func<string, CancellationToken, Task> _verifyAndStore;
    private readonly CancellationTokenSource _closed;

    public ApiKeyWindow(Func<string, CancellationToken, Task> verifyAndStore, bool dark, CancellationToken cancellationToken)
    {
        _verifyAndStore = verifyAndStore;
        _closed = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        InitializeComponent();
        NativeTheme.Apply(this, dark);
        Loaded += (_, _) => KeyBox.Focus();
        Closed += (_, _) =>
        {
            KeyBox.Clear();
            _closed.Cancel();
        };
    }

    public void Dispose() => _closed.Dispose();

    private async void OnSave(object sender, RoutedEventArgs e)
    {
        SaveButton.IsEnabled = KeyBox.IsEnabled = false;
        Show("Bağlantı test ediliyor...", "Muted");
        try
        {
            await _verifyAndStore(KeyBox.Password, _closed.Token);
            DialogResult = true;
        }
        catch (AppException error)
        {
            Show($"{ErrorCatalog.Get(error.Code).UserMessage} ({error.Code})", "Danger");
        }
        catch (OperationCanceledException) when (_closed.IsCancellationRequested)
        {
            // Pencere kapatıldı.
            return;
        }
        finally
        {
            SaveButton.IsEnabled = KeyBox.IsEnabled = true;
        }

        KeyBox.Focus();
        KeyBox.SelectAll();
    }

    private void Show(string text, string brush)
    {
        Status.Text = text;
        Status.Foreground = (Brush)Resources[brush];
    }
}
