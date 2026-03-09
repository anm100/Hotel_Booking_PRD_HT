namespace BookingService.Infrastructure.Auth;

public static class MockUserStore
{
    public static readonly IReadOnlyList<MockUser> Users = new List<MockUser>
    {
        new("1", "admin", "admin123", "Administrator"),
        new("2", "agent", "agent123", "BookingAgent")
    };
}

public record MockUser(string Id, string Username, string Password, string Role);
