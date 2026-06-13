# MoodTale Desktop — Frontend

Cross-platform desktop client for the MoodTale storytelling API.  
Built with **.NET 8**, **C#**, and **Avalonia UI 12**.

This repository contains **only the frontend**. It requires a running MoodTale backend (REST API) at a configurable URL.

---

## Table of Contents

1. [What This App Does](#what-this-app-does)
2. [Technologies Used](#technologies-used)
3. [Project Structure](#project-structure)
4. [Source Files Explained](#source-files-explained)
5. [OOP Concepts](#oop-concepts)
6. [Architecture & Data Flow](#architecture--data-flow)
7. [UI Screens](#ui-screens)
8. [API Endpoints Used](#api-endpoints-used)
9. [Configuration](#configuration)
10. [Prerequisites](#prerequisites)
11. [How to Run](#how-to-run)
12. [Visual Studio](#visual-studio-windows)
13. [VS Code / CLI](#vs-code--cli)
14. [Build & Publish](#build--publish)
15. [Troubleshooting](#troubleshooting)
16. [Assignment Submission](#assignment-submission)

---

## What This App Does

MoodTale Desktop is a native GUI application that lets users:

| Feature | Description |
|---------|-------------|
| **Sign up / Sign in** | Register or log in with email and password |
| **Configure API URL** | Point the app at local or deployed backend |
| **Browse moods** | Load mood list from API; pick preset or type custom mood |
| **Manage chats** | Create, select, and delete story chats |
| **Start stories** | Generate an AI story opening for the selected mood |
| **Continue stories** | Send messages; AI continues the narrative |
| **Change mood mid-chat** | Editable mood combo sends updated mood on start/send |
| **Log out** | Clears session and returns to login screen |

The app runs on **Windows** and **Linux** (macOS supported by Avalonia with standard .NET setup).

---

## Technologies Used

| Category | Technology | Version | Purpose |
|----------|------------|---------|---------|
| Language | C# | 12 (.NET 8) | Application logic |
| Runtime | .NET | 8.0 | Cross-platform runtime |
| UI framework | Avalonia UI | 12.0.4 | Native desktop GUI (Windows/Linux) |
| Theme | FluentTheme | 12.0.4 | Modern light/dark system theme |
| Font | Inter | 12.0.4 | Clean UI typography |
| HTTP | `HttpClient` | Built-in | REST API calls |
| JSON | `System.Text.Json` | Built-in | Request/response serialization |
| Collections | `ObservableCollection<T>` | Built-in | UI data binding for lists |
| Auth | JWT Bearer token | — | Stored in memory after login |

### NuGet packages (`MoodTale.csproj`)

```xml
Avalonia                          12.0.4
Avalonia.Desktop                  12.0.4
Avalonia.Themes.Fluent            12.0.4
Avalonia.Fonts.Inter              12.0.4
AvaloniaUI.DiagnosticsSupport     2.2.1   (Debug only)
```

### What we deliberately did NOT use

| Not used | Why |
|----------|-----|
| XAML (`.axaml`) | Entire UI is built in pure C# for clarity |
| MVVM / ViewModels | Logic lives in window classes — easier to read for OOP projects |
| Separate class library | Single project, four source files |
| Entity Framework | No local database; all data from API |
| Third-party HTTP libraries | Built-in `HttpClient` is sufficient |

---

## Project Structure

```
moodtale-desktop/
├── Program.cs              # Application entry + Avalonia bootstrap
├── Api.cs                  # HTTP client, session, config, service registry
├── Auth.cs                 # Authentication models, service, login window
├── Chats.cs                # Moods/chats models, services, main story window
├── MoodTale.csproj         # Project file (required to build — not source logic)
├── MoodTale.sln            # Solution file (open in Visual Studio)
├── .env.example            # Sample API URL configuration
├── Properties/
│   └── launchSettings.json # VS / dotnet run profile
├── .vscode/                # Optional VS Code tasks
├── README.md               # This file
├── bin/                    # Build output (generated — do not submit)
└── obj/                    # Build cache (generated — do not submit)
```

**Your assignment source code = the 4 `.cs` files.**  
`MoodTale.csproj` and `MoodTale.sln` are required to compile and run.

---

## Source Files Explained

### `Program.cs` — Application entry point

| Item | Details |
|------|---------|
| `Program.Main()` | Starts Avalonia with `[STAThread]` (required for UI on Windows) |
| `Program.Build()` | Configures platform detection, Inter font, debug tools |
| `App` class | Extends `Application`; loads Fluent theme, calls `AppServices.Init()`, opens `AuthWindow` |

### `Api.cs` — Shared infrastructure

| Class / Type | Role |
|--------------|------|
| `AppConfig` | Reads `MOODTALE_API_URL` from `.env` or environment; fallback `http://127.0.0.1:8000` |
| `Session` | **Singleton** — stores JWT token and logged-in user (encapsulated private setters) |
| `ApiException` | Custom error type for failed API responses |
| `IApiClient` | **Interface** for HTTP operations |
| `ApiClient` | Implements GET/POST/DELETE; attaches Bearer token; parses JSON errors |
| `JsonSnakeCase` | Converts C# property names to `snake_case` for FastAPI |
| `BaseService` | **Abstract base class** — all services inherit shared `IApiClient` |
| `AppServices` | Creates and registers `AuthService`, `MoodService`, `ChatService` |

### `Auth.cs` — Authentication module

| Class | Role |
|-------|------|
| `UserDto`, `LoginRequest`, `SignupRequest`, `LoginResponse` | Data transfer objects matching API JSON |
| `IAuthService` | **Interface** — signup, login, logout, current user |
| `AuthService` | **Inherits `BaseService`** — calls `/auth/signup`, `/auth/login`; updates `Session` |
| `AuthWindow` | Login/signup UI built in C# (`Window`, `Grid`, `TextBox`, `Button`) |

### `Chats.cs` — Stories module

| Class | Role |
|-------|------|
| `MoodItem`, `MoodsResponse` | Mood list from API |
| `IMoodService` / `MoodService` | `GET /moods` |
| `ChatItem`, `MessageItem`, `StoryActionResponse`, etc. | Chat and message DTOs |
| `IChatService` / `ChatService` | Full chat CRUD + story start/continue |
| `ChatRow`, `StoryMsg`, `MoodPick` | UI display models (colors, labels) |
| `ChatWindow` | Main app UI — sidebar, chat list, message bubbles, mood combos |

---

## OOP Concepts

This project demonstrates standard object-oriented programming patterns:

### 1. Encapsulation

Data and behavior are bundled inside classes with controlled access.

```csharp
public sealed class Session
{
    public string? Token { get; private set; }  // external read, internal write
    public UserDto? User { get; private set; }
    private Session() { }  // cannot instantiate from outside
}
```

Services hide HTTP details behind public methods (`LoginAsync`, `ListAsync`, etc.).

### 2. Singleton

Only one logged-in session exists for the entire application.

```csharp
private static readonly Lazy<Session> _instance = new(() => new Session());
public static Session Instance => _instance.Value;
```

### 3. Interface (Abstraction)

Services depend on contracts, not concrete HTTP implementation.

```csharp
public interface IAuthService { ... }
public interface IChatService { ... }
public interface IMoodService { ... }
public interface IApiClient { ... }
```

### 4. Inheritance

All API services share a common base:

```csharp
public abstract class BaseService
{
    protected IApiClient Api { get; }
    protected BaseService(IApiClient api) => Api = api;
}

public sealed class AuthService : BaseService, IAuthService { ... }
public sealed class ChatService : BaseService, IChatService { ... }
public sealed class MoodService : BaseService, IMoodService { ... }
```

### 5. Polymorphism

`AppServices` registers implementations through interfaces:

```csharp
IApiClient api = new ApiClient(_baseUrl, () => Session.Instance.Token);
Auth = new AuthService(api);
Chats = new ChatService(api);
Moods = new MoodService(api);
```

UI code calls `AppServices.Auth`, `AppServices.Chats`, `AppServices.Moods` without knowing HTTP internals.

### 6. Separation of concerns (module layout)

| Module | File | Responsibility |
|--------|------|----------------|
| Core / HTTP | `Api.cs` | Transport, config, session, DI |
| Auth | `Auth.cs` | Identity + login UI |
| Chats + Moods | `Chats.cs` | Stories + main UI |

This mirrors a backend router structure (`/auth`, `/chats`, `/moods`).

---

## Architecture & Data Flow

```
┌─────────────┐     ┌──────────────┐     ┌─────────────┐     ┌──────────────┐
│ AuthWindow  │     │  ChatWindow  │     │ AppServices │     │  ApiClient   │
│  ChatWindow │ ──► │ Auth/Chat/   │ ──► │  (registry) │ ──► │  HttpClient  │
│  (UI layer) │     │ Mood Service │     │             │     │              │
└─────────────┘     └──────────────┘     └──────┬──────┘     └──────┬───────┘
                                                  │                    │
                                                  ▼                    ▼
                                           ┌─────────────┐     ┌──────────────┐
                                           │   Session   │     │ MoodTale API │
                                           │  (JWT token)│     │   (backend)  │
                                           └─────────────┘     └──────────────┘
```

**Login flow:**

1. User enters email/password → `AuthService.LoginAsync()`
2. API returns `access_token` + `user` → stored in `Session`
3. `AuthWindow` closes → `ChatWindow` opens
4. All authenticated requests send `Authorization: Bearer <token>`

**Story flow:**

1. `ChatService.CreateAsync(mood)` → new chat ID
2. `ChatService.StartAsync(id, text, mood)` → first AI story segment
3. `ChatService.SendAsync(id, text, mood)` → continuation
4. Messages displayed in `ObservableCollection<StoryMsg>` with user/AI bubble colors

---

## UI Screens

### Login window (`AuthWindow`)

- API URL text field (pre-filled from config)
- Email, password fields
- Toggle: Sign in ↔ Create account (shows username field)
- Error status in red
- Pure C# layout: `Grid` + `StackPanel` — no XAML files

### Main window (`ChatWindow`)

| Area | Controls |
|------|----------|
| **Sidebar** | Welcome message, mood combo (new chat), chat list, Delete, Log out |
| **Story panel** | Status bar, scrollable messages, story mood combo |
| **Start section** | Optional opening text + **Start Story** (shown when chat has no messages) |
| **Input section** | Message box + **Send** (Enter to send, Shift+Enter for newline) |

**UI techniques used:**

- `FuncDataTemplate<T>` — custom list item rendering for chats and messages
- `ObservableCollection<T>` — auto-updates list when items added/removed
- Async event handlers — `async void` click handlers call API without freezing UI
- Dark theme colors defined as static `IBrush` fields

---

## API Endpoints Used

The frontend calls these backend routes (all JSON, snake_case on wire):

| Method | Endpoint | Auth | Used by |
|--------|----------|------|---------|
| POST | `/auth/signup` | No | `AuthService.SignupAsync` |
| POST | `/auth/login` | No | `AuthService.LoginAsync` |
| GET | `/moods` | No | `MoodService.GetAllAsync` |
| GET | `/chats` | Yes | `ChatService.ListAsync` |
| POST | `/chats` | Yes | `ChatService.CreateAsync` |
| GET | `/chats/{id}` | Yes | `ChatService.GetAsync` |
| POST | `/chats/{id}/start` | Yes | `ChatService.StartAsync` |
| POST | `/chats/{id}/messages` | Yes | `ChatService.SendAsync` |
| DELETE | `/chats/{id}` | Yes | `ChatService.DeleteAsync` |

**JSON naming:** C# uses PascalCase internally; `JsonSnakeCase` policy sends `access_token`, `user_message`, etc. to match FastAPI.

---

## Configuration

### API URL priority (highest first)

1. Value typed on the **login screen** (per-session override)
2. `MOODTALE_API_URL` environment variable
3. `.env` file in project folder or next to the executable
4. Default fallback: `http://127.0.0.1:8000`

### Setup `.env`

```bash
cp .env.example .env
```

Edit `.env`:

```env
MOODTALE_API_URL=http://127.0.0.1:8000
```

For a deployed API:

```env
MOODTALE_API_URL=https://your-api.example.com
```

---

## Prerequisites

| Requirement | Version | Install |
|-------------|---------|---------|
| .NET SDK | 8.0+ | https://dotnet.microsoft.com/download |
| MoodTale API | running | Separate backend project must be up at configured URL |
| Linux UI libs | — | `sudo apt install libx11-6 libice6 libsm6 libfontconfig1` |

Verify:

```bash
dotnet --version   # 8.0.x
```

---

## How to Run

**Important:** Start the backend first, then the desktop app.

### Linux

```bash
# Terminal 1 — backend (separate moodtale-api project)
cd ~/Desktop/moodtale-api
source venv/bin/activate
uvicorn main:app --reload

# Terminal 2 — frontend
cd ~/Desktop/moodtale-desktop
dotnet run
```

### Windows (CMD / PowerShell)

```cmd
REM Terminal 1 — backend
cd Desktop\moodtale-api
venv\Scripts\activate
uvicorn main:app --reload

REM Terminal 2 — frontend
cd Desktop\moodtale-desktop
dotnet run
```

### First-time build

```bash
cd moodtale-desktop
dotnet build
```

First build downloads Avalonia packages (~1–3 minutes).

---

## Visual Studio (Windows)

1. Install **Visual Studio 2022** with **.NET desktop development** workload
2. Install **.NET 8 SDK**
3. Open `MoodTale.sln`
4. Set **MoodTale** as startup project
5. Ensure backend is running
6. Press **F5**

Optional: [Avalonia for Visual Studio](https://marketplace.visualstudio.com/items?itemName=AvaloniaTeam.AvaloniaVS) extension.

---

## VS Code / CLI

```bash
cd moodtale-desktop
dotnet build MoodTale.csproj
dotnet run --project MoodTale.csproj
```

Or from the project folder:

```bash
dotnet run
```

---

## Build & Publish

Debug build (development):

```bash
dotnet build -c Debug
```

Release publish — Windows portable:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -o ./publish
```

Run: `./publish/MoodTale.exe`

Release publish — Linux:

```bash
dotnet publish -c Release -r linux-x64 --self-contained true -o ./publish
```

Run: `./publish/MoodTale`

Copy `.env` next to the published executable if not using system environment variables.

---

## Troubleshooting

| Problem | Solution |
|---------|----------|
| Window does not open (Linux) | Install `libx11-6 libice6 libsm6 libfontconfig1` |
| `Connection refused` / login fails | Start backend; verify URL in `.env` or login screen |
| `Not logged in` on chat actions | Log out and log in again; check backend is running |
| `Story generation failed` | Backend issue (API key) — frontend is working |
| Build fails on first run | Run `dotnet restore`; check internet for NuGet |
| `dotnet` not found | Install .NET 8 SDK (not just runtime) |
| NuGet timeout | Retry `dotnet restore` or `dotnet build` |
| App closes after login | Ensure latest `Auth.cs` calls `chat.Show()` before `Close()` |

---

## Assignment Submission

**Include:**

| File | Required |
|------|----------|
| `Program.cs` | Yes — source |
| `Api.cs` | Yes — source |
| `Auth.cs` | Yes — source |
| `Chats.cs` | Yes — source |
| `MoodTale.csproj` | Yes — to build |
| `MoodTale.sln` | Yes — for Visual Studio |
| `.env.example` | Optional — documents config |
| `README.md` | Yes — documentation |

**Do not submit:** `bin/`, `obj/`, `.env` (may contain secrets)

**OOP checklist for report:**

- [ ] Encapsulation — `Session`, service classes
- [ ] Singleton — `Session.Instance`
- [ ] Interface — `IApiClient`, `IAuthService`, `IChatService`, `IMoodService`
- [ ] Inheritance — `BaseService` → concrete services
- [ ] Polymorphism — services use `IApiClient` interface
- [ ] Separation of concerns — 4-file module layout

---

## Frontend Status

| Check | Status |
|-------|--------|
| Builds without errors | Yes |
| Builds without warnings | Yes |
| 4 source files only | Yes |
| Cross-platform (Avalonia) | Yes |
| OOP patterns documented | Yes |
| Pure C# UI (no XAML) | Yes |
| JWT auth integration | Yes |
| Full chat/story workflow | Yes |

**Frontend is complete and ready for demo / submission.**
