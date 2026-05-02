using Microsoft.JSInterop;
using System.Net.Http.Json;

namespace ErrorHandlingDemo.Client.Services;

public class UserService
{
    private readonly IJSRuntime _jsRuntime;
    private readonly HttpClient _httpClient;
    private DemoUser _currentUser;
    private bool _initialized = false;
    private const string StorageKey = "globomantics_current_user_id";
    
    public static List<DemoUser> AvailableUsers { get; } = new()
    {
        new DemoUser { Id = 1, Name = "Sarah Johnson", Email = "sarah.johnson@globomantics.com" },
        new DemoUser { Id = 2, Name = "Michael Williams", Email = "michael.williams@globomantics.com" },
        new DemoUser { Id = 3, Name = "Emily Brown", Email = "emily.brown@globomantics.com" }
    };

    public UserService(IJSRuntime jsRuntime, HttpClient httpClient)
    {
        _jsRuntime = jsRuntime;
        _httpClient = httpClient;
        _currentUser = AvailableUsers[0]; // Default to first user
    }

    public DemoUser CurrentUser => _currentUser;

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        
        try
        {
            var storedId = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (int.TryParse(storedId, out var userId))
            {
                _currentUser = AvailableUsers.FirstOrDefault(u => u.Id == userId) ?? AvailableUsers[0];
            }
            
            // Issue auth cookie for the current user
            await SwitchAuthCookieAsync(_currentUser);
        }
        catch
        {
            // localStorage might not be available during prerendering
        }
        
        _initialized = true;
    }

    public async Task SetCurrentUserAsync(int userId)
    {
        _currentUser = AvailableUsers.FirstOrDefault(u => u.Id == userId) ?? AvailableUsers[0];
        
        try
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, userId.ToString());
            
            // Issue auth cookie for the new user
            await SwitchAuthCookieAsync(_currentUser);
        }
        catch
        {
            // localStorage might not be available
        }
    }

    private async Task SwitchAuthCookieAsync(DemoUser user)
    {
        try
        {
            await _httpClient.PostAsJsonAsync("api/demo-auth/switch-user", new
            {
                name = user.Name,
                email = user.Email
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to switch auth cookie: {ex.Message}");
        }
    }

    public void SetCurrentUser(int userId)
    {
        _currentUser = AvailableUsers.FirstOrDefault(u => u.Id == userId) ?? AvailableUsers[0];
    }

    public event Action? OnUserChanged;

    public void NotifyUserChanged() => OnUserChanged?.Invoke();
}

public class DemoUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}
