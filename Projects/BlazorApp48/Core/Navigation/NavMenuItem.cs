namespace Navigation;

public sealed class NavMenuItem
{
    public int Id { get; set; }
    public string Group { get; set; } = "";
    public string Text { get; set; } = "";
    public string Url { get; set; } = "";
    public string Icon { get; set; } = "";
    public string Color { get; set; } = "#d7d7d7";
    public int Order { get; set; }
    public bool ShowInMenu { get; set; } = true;
    public bool AllowAnonymous { get; set; }
    public string[] Roles { get; set; } = [];

    public NavMenuItem Copy() => new()
    {
        Id = Id, Group = Group, Text = Text, Url = Url, Icon = Icon, Color = Color,
        Order = Order, ShowInMenu = ShowInMenu, AllowAnonymous = AllowAnonymous,
        Roles = [.. Roles]
    };
}
