using System.Security.Claims;
using Hospital_Management_System.Data;
using Hospital_Management_System.Data.Appointments;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Hospital_Management_System.Services.Notifications;

public class NotificationService
{
    private readonly IDbContextFactory<ApplicationDbContext> _factory;

    private readonly AuthenticationStateProvider _authProvider;

    public NotificationService(
        IDbContextFactory<ApplicationDbContext> factory,
        AuthenticationStateProvider authProvider)
    {
        _factory = factory;
        _authProvider = authProvider;
    }

    // Retrieve notifications belonging to the connected user.

    public async Task<List<Notification>> GetNotificationsAsync(
        bool unreadOnly = false)
    {
        var userId = await GetCurrentUserIdAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        var query = db.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId);

        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        return await query
            .OrderByDescending(n => n.CreatedAt)
            .ThenByDescending(n => n.Id)
            .ToListAsync();
    }

    // Count unread notifications.

    public async Task<int> GetUnreadCountAsync()
    {
        var userId = await GetCurrentUserIdAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        return await db.Notifications.CountAsync(n =>
            n.UserId == userId &&
            !n.IsRead);
    }

    // Mark a single notification as read.

    public async Task<bool> MarkAsReadAsync(int notificationId)
    {
        var userId = await GetCurrentUserIdAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        var notification = await db.Notifications
            .FirstOrDefaultAsync(n =>
                n.Id == notificationId &&
                n.UserId == userId);

        if (notification is null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;

            await db.SaveChangesAsync();
        }

        return true;
    }

    // Mark all notifications as read.

    public async Task<int> MarkAllAsReadAsync()
    {
        var userId = await GetCurrentUserIdAsync();

        await using var db =
            await _factory.CreateDbContextAsync();

        var now = DateTime.UtcNow;

        return await db.Notifications
            .Where(n =>
                n.UserId == userId &&
                !n.IsRead)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(n => n.IsRead, true)
                .SetProperty(n => n.ReadAt, (DateTime?)now));
    }

    // Identify the connected user securely.

    private async Task<string> GetCurrentUserIdAsync()
    {
        var state = await _authProvider
            .GetAuthenticationStateAsync();

        if (state.User.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException(
                "Authentication required.");
        }

        return state.User.FindFirstValue(
            ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException(
                "User account not found.");
    }
}