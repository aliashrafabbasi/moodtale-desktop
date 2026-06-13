using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;

namespace MoodTale;

// File 3/4 — auth models, service, login window

public sealed class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class SignupRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public sealed class LoginResponse
{
    public string AccessToken { get; set; } = string.Empty;
    public UserDto User { get; set; } = new();
}

// ─── Service (Interface + Inheritance) ──────────────────────────────

public interface IAuthService
{
    UserDto? CurrentUser { get; }
    Task SignupAsync(SignupRequest req);
    Task LoginAsync(LoginRequest req);
    void Logout();
}

public sealed class AuthService : BaseService, IAuthService
{
    public AuthService(IApiClient api) : base(api) { }

    public UserDto? CurrentUser => Session.Instance.User;

    public Task SignupAsync(SignupRequest req) =>
        Api.PostAsync<object>("auth/signup", req);

    public async Task LoginAsync(LoginRequest req)
    {
        var res = await Api.PostAsync<LoginResponse>("auth/login", req);
        Session.Instance.SetLogin(res.AccessToken, res.User);
    }

    public void Logout() => Session.Instance.Clear();
}

// ─── Login / Signup window (pure C#, no .axaml) ──────────────────────

public sealed class AuthWindow : Window
{
    private readonly TextBox _apiUrl = new() { PlaceholderText = AppConfig.FallbackLocalUrl };
    private readonly TextBox _email = new() { PlaceholderText = "your@email.com" };
    private readonly TextBox _password = new() { PasswordChar = '•', PlaceholderText = "password" };
    private readonly TextBox _username = new() { PlaceholderText = "display name" };
    private readonly StackPanel _signupFields = new() { Spacing = 12 };
    private readonly TextBlock _status = new() { Foreground = Brushes.IndianRed, TextWrapping = TextWrapping.Wrap };
    private readonly Button _primary = new() { Content = "Sign In", Height = 40, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button _toggle = new() { Content = "Create an account", HorizontalAlignment = HorizontalAlignment.Stretch };

    private bool _signupMode;
    private bool _busy;

    public AuthWindow()
    {
        Title = "MoodTale — Sign In";
        Width = 420;
        Height = 520;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        AppServices.Init();
        _apiUrl.Text = AppServices.BaseUrl;

        _signupFields.Children.Add(new TextBlock { Text = "Username" });
        _signupFields.Children.Add(_username);
        _signupFields.IsVisible = false;

        _primary.Click += OnLoginClick;
        _toggle.Click += (_, _) => { _signupMode = !_signupMode; UpdateUi(); };

        Content = new Grid
        {
            Margin = new Thickness(28),
            RowDefinitions = new RowDefinitions("Auto,*,Auto"),
            Children =
            {
                Header("MoodTale", "Mood-based stories"),
                FormPanel(),
                FooterPanel(),
            }
        };
    }

    private Control Header(string title, string subtitle) =>
        new StackPanel
        {
            Spacing = 4,
            Children =
            {
                new TextBlock { Text = title, FontSize = 28, FontWeight = FontWeight.Bold },
                new TextBlock { Text = subtitle, Opacity = 0.7 },
            }
        };

    private Control FormPanel()
    {
        var form = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 12,
            Children =
            {
                Label("API URL"), _apiUrl,
                Label("Email"), _email,
                Label("Password"), _password,
                _signupFields,
                _status,
            }
        };
        Grid.SetRow(form, 1);
        return form;
    }

    private Control FooterPanel()
    {
        var footer = new StackPanel
        {
            Spacing = 10,
            Children = { _primary, _toggle }
        };
        Grid.SetRow(footer, 2);
        return footer;
    }

    private static TextBlock Label(string text) => new() { Text = text };

    private async void OnLoginClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (_busy) return;
        _busy = true;
        UpdateUi();

        try
        {
            AppServices.Init(_apiUrl.Text?.Trim());

            if (_signupMode)
            {
                _status.Text = "Creating account…";
                await AppServices.Auth.SignupAsync(new SignupRequest
                {
                    Username = _username.Text?.Trim() ?? "",
                    Email = _email.Text?.Trim() ?? "",
                    Password = _password.Text ?? "",
                });
            }

            _status.Text = "Signing in…";
            await AppServices.Auth.LoginAsync(new LoginRequest
            {
                Email = _email.Text?.Trim() ?? "",
                Password = _password.Text ?? "",
            });

            var chat = new ChatWindow();
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
                d.MainWindow = chat;
            chat.Show();
            Close();
        }
        catch (ApiException ex) { _status.Text = ex.Message; }
        catch (Exception ex) { _status.Text = ex.Message; }
        finally { _busy = false; UpdateUi(); }
    }

    private void UpdateUi()
    {
        _signupFields.IsVisible = _signupMode;
        _primary.Content = _signupMode ? "Create Account" : "Sign In";
        _toggle.Content = _signupMode ? "Already have an account?" : "Create an account";
        _primary.IsEnabled = !_busy;
        _toggle.IsEnabled = !_busy;
    }
}
