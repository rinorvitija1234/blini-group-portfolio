namespace RestaurantPOS;

public sealed class StaffUser
{
    public StaffUser(long id, string username, string fullName, string role)
    {
        Id = id;
        Username = username;
        FullName = fullName;
        Role = role;
    }

    public long Id { get; }
    public string Username { get; }
    public string FullName { get; }
    public string Role { get; }
    public bool CanManage => Role == "admin" || Role == "manager";
    public bool IsAdmin => Role == "admin";
}

public static class Session
{
    public static StaffUser CurrentUser { get; set; } = new(0, "", "", "");
}
