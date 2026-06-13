using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MoodTale;

// File 4/4 — moods + chats API + main story window

// ─── Mood models & service ──────────────────────────────────────────

public sealed class MoodItem
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
}

public sealed class MoodsResponse
{
    public List<MoodItem> Moods { get; set; } = [];
}

public interface IMoodService
{
    Task<MoodsResponse> GetAllAsync();
}

public sealed class MoodService : BaseService, IMoodService
{
    public MoodService(IApiClient api) : base(api) { }
    public Task<MoodsResponse> GetAllAsync() => Api.GetAsync<MoodsResponse>("moods");
}

// ─── Chat models ────────────────────────────────────────────────────

public sealed class ChatMeta
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Mood { get; set; }
}

public sealed class ChatItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Mood { get; set; }
    public string? LastMessagePreview { get; set; }
}

public sealed class MessageItem
{
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
}

public sealed class ChatListResponse
{
    public List<ChatItem> Chats { get; set; } = [];
}

public sealed class ChatDetailResponse
{
    public ChatMeta Chat { get; set; } = new();
    public int MessageCount { get; set; }
    public List<MessageItem> Messages { get; set; } = [];
}

public sealed class CreateChatResponse
{
    public ChatMeta Chat { get; set; } = new();
}

public sealed class StoryActionResponse
{
    public string Mood { get; set; } = string.Empty;
    public string Story { get; set; } = string.Empty;
    public MessageItem UserMessage { get; set; } = new();
    public MessageItem AiMessage { get; set; } = new();
}

public sealed class DeleteChatResponse
{
    public bool Success { get; set; }
}

// ─── Chat service (Interface + Inheritance) ─────────────────────────

public interface IChatService
{
    Task<ChatListResponse> ListAsync();
    Task<CreateChatResponse> CreateAsync(string mood);
    Task<ChatDetailResponse> GetAsync(int id);
    Task<StoryActionResponse> StartAsync(int id, string text, string? mood);
    Task<StoryActionResponse> SendAsync(int id, string text, string? mood);
    Task DeleteAsync(int id);
}

public sealed class ChatService : BaseService, IChatService
{
    public ChatService(IApiClient api) : base(api) { }

    public Task<ChatListResponse> ListAsync() =>
        Api.GetAsync<ChatListResponse>("chats", auth: true);

    public Task<CreateChatResponse> CreateAsync(string mood) =>
        Api.PostAsync<CreateChatResponse>("chats", new { mood }, auth: true);

    public Task<ChatDetailResponse> GetAsync(int id) =>
        Api.GetAsync<ChatDetailResponse>($"chats/{id}", auth: true);

    public Task<StoryActionResponse> StartAsync(int id, string text, string? mood) =>
        Api.PostAsync<StoryActionResponse>($"chats/{id}/start", new { text, mood }, auth: true);

    public Task<StoryActionResponse> SendAsync(int id, string text, string? mood) =>
        Api.PostAsync<StoryActionResponse>($"chats/{id}/messages", new { text, mood }, auth: true);

    public Task DeleteAsync(int id) =>
        Api.DeleteAsync<DeleteChatResponse>($"chats/{id}", auth: true);
}

// ─── UI display helpers ─────────────────────────────────────────────

public sealed class ChatRow
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public string Mood { get; init; } = "";
    public string Preview { get; init; } = "";
}

public sealed class StoryMsg
{
    private static readonly IBrush UserBg = new SolidColorBrush(Color.Parse("#0f3460"));
    private static readonly IBrush AiBg = new SolidColorBrush(Color.Parse("#2d2d44"));

    public string Role { get; init; } = "";
    public string Content { get; init; } = "";
    public string Label => Role == "user" ? "You" : "MoodTale";
    public IBrush Background => Role == "user" ? UserBg : AiBg;
}

public sealed class MoodPick
{
    public string Id { get; init; } = "";
    public string Label { get; init; } = "";
    public override string ToString() => Label;
}

// ─── Main window ────────────────────────────────────────────────────

public sealed class ChatWindow : Window
{
    private static readonly IBrush SidebarBg = new SolidColorBrush(Color.Parse("#16213e"));
    private static readonly IBrush MainBg = new SolidColorBrush(Color.Parse("#1a1a2e"));
    private static readonly IBrush Muted = new SolidColorBrush(Color.Parse("#aaaaaa"));
    private static readonly IBrush StatusColor = new SolidColorBrush(Color.Parse("#ffb4b4"));

    private readonly ObservableCollection<ChatRow> _chats = [];
    private readonly ObservableCollection<StoryMsg> _messages = [];
    private readonly ObservableCollection<MoodPick> _moods = [];

    private readonly TextBlock _welcome = new() { Foreground = Brushes.White, FontSize = 18, FontWeight = FontWeight.SemiBold };
    private readonly ListBox _chatList = new();
    private readonly ComboBox _moodCombo = new() { IsEditable = true, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ComboBox _storyMoodCombo = new() { IsEditable = true, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly ItemsControl _messageList = new();
    private readonly ScrollViewer _scroll = new();
    private readonly TextBlock _status = new() { Foreground = StatusColor, TextWrapping = TextWrapping.Wrap, MinHeight = 20 };
    private readonly TextBox _startBox = new() { PlaceholderText = "Describe the scene or feeling…", AcceptsReturn = true, MinHeight = 56 };
    private readonly TextBox _inputBox = new() { PlaceholderText = "Continue the story…", AcceptsReturn = true, MinHeight = 48 };
    private readonly StackPanel _moodPanel = new() { Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
    private readonly StackPanel _startPanel = new() { Spacing = 8, Margin = new Thickness(0, 8, 0, 0) };
    private readonly Button _newChatBtn = new() { Content = "+ New Chat", HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Button _startBtn = new() { Content = "Start Story", Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Stretch };
    private readonly Button _sendBtn = new() { Content = "Send", Margin = new Thickness(8, 0, 0, 0), MinWidth = 88 };
    private readonly Button _deleteBtn = new() { Content = "Delete chat", Margin = new Thickness(0, 8, 0, 0) };
    private readonly Button _logoutBtn = new() { Content = "Log out", Margin = new Thickness(0, 8, 0, 0) };

    private int? _chatId;
    private string _storyMood = "";
    private bool _busy;

    public ChatWindow()
    {
        Title = "MoodTale";
        Width = 960;
        Height = 640;
        MinWidth = 800;
        MinHeight = 500;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = MainBg;

        _welcome.Text = $"Hello, {AppServices.Auth.CurrentUser?.Username ?? "Reader"}";

        SetupTemplates();
        _chatList.ItemsSource = _chats;
        _messageList.ItemsSource = _messages;
        _moodCombo.ItemsSource = _moods;
        _storyMoodCombo.ItemsSource = _moods;
        _scroll.Content = _messageList;

        _newChatBtn.Click += async (_, _) => await NewChat();
        _chatList.SelectionChanged += async (_, _) => await OnChatPick();
        _startBtn.Click += async (_, _) => await StartStory();
        _sendBtn.Click += async (_, _) => await SendMessage();
        _inputBox.KeyDown += async (_, e) =>
        {
            if (e.Key == Key.Enter && !e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                e.Handled = true;
                await SendMessage();
            }
        };
        _deleteBtn.Click += async (_, _) => await DeleteChat();
        _logoutBtn.Click += (_, _) => Logout();

        Content = BuildLayout();
        Loaded += async (_, _) => await Init();
    }

    private void SetupTemplates()
    {
        _chatList.ItemTemplate = new FuncDataTemplate<ChatRow>((c, _) => new StackPanel
        {
            Margin = new Thickness(0, 6),
            Spacing = 2,
            Children =
            {
                new TextBlock { Text = c!.Title, Foreground = Brushes.White, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = c.Mood, Foreground = new SolidColorBrush(Color.Parse("#7eb8da")), FontSize = 10 },
                new TextBlock { Text = c.Preview, Foreground = new SolidColorBrush(Color.Parse("#888888")), FontSize = 11, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis },
            }
        }, true);

        _messageList.ItemTemplate = new FuncDataTemplate<StoryMsg>((m, _) => new Border
        {
            Margin = new Thickness(0, 8),
            Padding = new Thickness(14),
            CornerRadius = new CornerRadius(10),
            MaxWidth = 720,
            Background = m!.Background,
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = m.Label, FontSize = 11, Foreground = Muted },
                    new TextBlock { Text = m.Content, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, LineHeight = 22 },
                }
            }
        }, true);

        var moodTpl = new FuncDataTemplate<MoodPick>((m, _) => new TextBlock { Text = m!.Label }, true);
        _moodCombo.ItemTemplate = moodTpl;
        _storyMoodCombo.ItemTemplate = moodTpl;
    }

    private Control BuildLayout()
    {
        _moodPanel.Children.Add(new TextBlock { Text = "Story mood (pick or type your own)", Foreground = Muted, FontSize = 12 });
        _moodPanel.Children.Add(_storyMoodCombo);

        var startGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        startGrid.Children.Add(_startBox);
        startGrid.Children.Add(_startBtn);
        Grid.SetColumn(_startBtn, 1);
        _startPanel.Children.Add(new TextBlock { Text = "Opening message (optional)", Foreground = Muted, FontSize = 12 });
        _startPanel.Children.Add(startGrid);

        var inputGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 12, 0, 0) };
        inputGrid.Children.Add(_inputBox);
        inputGrid.Children.Add(_sendBtn);
        Grid.SetColumn(_sendBtn, 1);

        var sidebar = new Border
        {
            Background = SidebarBg,
            Padding = new Thickness(16),
            Child = new Grid
            {
                RowDefinitions = new RowDefinitions("Auto,Auto,*,Auto,Auto"),
                Children =
                {
                    new StackPanel
                    {
                        Spacing = 4,
                        Children =
                        {
                            _welcome,
                            new TextBlock { Text = "Your stories", Foreground = Muted, FontSize = 12 },
                        }
                    },
                    SideMoodPicker(),
                    _chatList,
                    _deleteBtn,
                    _logoutBtn,
                }
            }
        };
        Grid.SetRow(_chatList, 2);
        Grid.SetRow(_deleteBtn, 3);
        Grid.SetRow(_logoutBtn, 4);

        var main = new Grid
        {
            Margin = new Thickness(20),
            RowDefinitions = new RowDefinitions("Auto,*,Auto,Auto,Auto"),
            Children = { _status, _scroll, _moodPanel, _startPanel, inputGrid }
        };
        Grid.SetRow(_scroll, 1);
        Grid.SetRow(_moodPanel, 2);
        Grid.SetRow(_startPanel, 3);
        Grid.SetRow(inputGrid, 4);

        var root = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("260,*"),
            Background = MainBg,
            Children = { sidebar, main }
        };
        Grid.SetColumn(main, 1);
        return root;
    }

    private Control SideMoodPicker()
    {
        var panel = new StackPanel
        {
            Margin = new Thickness(0, 16, 0, 12),
            Spacing = 8,
            Children =
            {
                new TextBlock { Text = "New story mood", Foreground = new SolidColorBrush(Color.Parse("#cccccc")), FontSize = 12 },
                _moodCombo,
                _newChatBtn,
            }
        };
        Grid.SetRow(panel, 1);
        return panel;
    }

    // ─── Data loading ─────────────────────────────────────────────────

    private async Task Init()
    {
        try
        {
            var res = await AppServices.Moods.GetAllAsync();
            _moods.Clear();
            foreach (var m in res.Moods)
                _moods.Add(new MoodPick { Id = m.Id, Label = m.Label });
            if (_moodCombo.SelectedItem is null && _moods.Count > 0)
                _moodCombo.SelectedItem = _moods[0];

            await ReloadChats();
            SyncUi();
        }
        catch (ApiException ex) { _status.Text = ex.Message; }
    }

    private async Task ReloadChats()
    {
        var res = await AppServices.Chats.ListAsync();
        _chats.Clear();
        foreach (var c in res.Chats)
        {
            _chats.Add(new ChatRow
            {
                Id = c.Id,
                Title = c.Title,
                Mood = c.Mood ?? "",
                Preview = c.LastMessagePreview ?? "No messages yet",
            });
        }
    }

    private async Task LoadChat(int id)
    {
        try
        {
            SetBusy(true);
            var d = await AppServices.Chats.GetAsync(id);
            _chatId = id;
            _messages.Clear();
            foreach (var m in d.Messages)
                _messages.Add(new StoryMsg { Role = m.Role, Content = m.Content });

            _storyMood = d.Chat.Mood ?? _storyMood;
            SyncStoryMood();
            _status.Text = d.MessageCount == 0 ? "No story yet — press Start Story." : "";
        }
        catch (ApiException ex) { _status.Text = ex.Message; }
        finally { SetBusy(false); }
    }

    // ─── Actions ──────────────────────────────────────────────────────

    private async Task NewChat()
    {
        var mood = ReadMood(_moodCombo);
        if (string.IsNullOrWhiteSpace(mood)) { _status.Text = "Pick or type a mood first."; return; }

        try
        {
            SetBusy(true, "Creating chat…");
            var created = await AppServices.Chats.CreateAsync(mood.Trim());
            await ReloadChats();
            _chatList.SelectedItem = _chats.FirstOrDefault(c => c.Id == created.Chat.Id);
            _chatId = created.Chat.Id;
            _storyMood = created.Chat.Mood ?? mood.Trim();
            _messages.Clear();
            SyncStoryMood();
            _status.Text = "Chat ready — press Start Story.";
        }
        catch (ApiException ex) { _status.Text = ex.Message; }
        finally { SetBusy(false); }
    }

    private async Task OnChatPick()
    {
        if (_chatList.SelectedItem is ChatRow row)
            await LoadChat(row.Id);
    }

    private async Task StartStory()
    {
        if (_chatId is null) { _status.Text = "Select or create a chat first."; return; }
        _storyMood = ReadMood(_storyMoodCombo);
        if (string.IsNullOrWhiteSpace(_storyMood)) { _status.Text = "Pick a story mood first."; return; }

        try
        {
            SetBusy(true, "Generating story…");
            var r = await AppServices.Chats.StartAsync(_chatId.Value, _startBox.Text?.Trim() ?? "", _storyMood.Trim());
            AddStoryResult(r);
            _storyMood = r.Mood;
            _startBox.Text = "";
            await ReloadChats();
            ScrollDown();
            _status.Text = "";
        }
        catch (ApiException ex) { _status.Text = ex.Message; }
        finally { SetBusy(false); }
    }

    private async Task SendMessage()
    {
        if (_chatId is null || string.IsNullOrWhiteSpace(_inputBox.Text)) return;
        _storyMood = ReadMood(_storyMoodCombo);

        try
        {
            SetBusy(true, "Writing next part…");
            var r = await AppServices.Chats.SendAsync(
                _chatId.Value,
                _inputBox.Text.Trim(),
                string.IsNullOrWhiteSpace(_storyMood) ? null : _storyMood.Trim());
            AddStoryResult(r);
            _storyMood = r.Mood;
            _inputBox.Text = "";
            await ReloadChats();
            ScrollDown();
            _status.Text = "";
        }
        catch (ApiException ex) { _status.Text = ex.Message; }
        finally { SetBusy(false); }
    }

    private async Task DeleteChat()
    {
        if (_chatId is null) return;
        try
        {
            SetBusy(true);
            await AppServices.Chats.DeleteAsync(_chatId.Value);
            _chatId = null;
            _chatList.SelectedItem = null;
            _messages.Clear();
            await ReloadChats();
            _status.Text = "Chat deleted.";
        }
        catch (ApiException ex) { _status.Text = ex.Message; }
        finally { SetBusy(false); }
    }

    private void Logout()
    {
        AppServices.Auth.Logout();
        var auth = new AuthWindow();
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
            d.MainWindow = auth;
        auth.Show();
        Close();
    }

    // ─── Helpers ──────────────────────────────────────────────────────

    private void AddStoryResult(StoryActionResponse r)
    {
        _messages.Add(new StoryMsg { Role = r.UserMessage.Role, Content = r.UserMessage.Content });
        _messages.Add(new StoryMsg { Role = r.AiMessage.Role, Content = r.Story });
    }

    private void SetBusy(bool busy, string? msg = null)
    {
        _busy = busy;
        if (msg is not null) _status.Text = msg;
        SyncUi();
    }

    private void SyncUi()
    {
        var has = _chatId.HasValue;
        var canStart = has && _messages.Count == 0;
        _moodPanel.IsVisible = has;
        _startPanel.IsVisible = canStart;
        _newChatBtn.IsEnabled = !_busy;
        _startBtn.IsEnabled = !_busy;
        _sendBtn.IsEnabled = !_busy && has;
        _deleteBtn.IsEnabled = !_busy && has;
    }

    private void SyncStoryMood()
    {
        if (string.IsNullOrWhiteSpace(_storyMood)) return;
        var m = _moods.FirstOrDefault(x =>
            x.Id.Equals(_storyMood, StringComparison.OrdinalIgnoreCase)
            || x.Label.Equals(_storyMood, StringComparison.OrdinalIgnoreCase));
        _storyMoodCombo.SelectedItem = m;
        _storyMoodCombo.Text = m?.Label ?? _storyMood;
    }

    private static string ReadMood(ComboBox combo)
    {
        var text = combo.Text?.Trim() ?? "";
        if (combo.SelectedItem is MoodPick pick)
        {
            if (string.IsNullOrEmpty(text)
                || text.Equals(pick.Label, StringComparison.OrdinalIgnoreCase)
                || text.Equals(pick.Id, StringComparison.OrdinalIgnoreCase))
                return pick.Id;
        }
        return text;
    }

    private void ScrollDown() => _scroll.Offset = new Vector(0, double.MaxValue);
}
