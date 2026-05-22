using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class User
{
    public int Id { get; set; }
    public string Username { get; set; }
    public string PasswordHash { get; set; }
    public string FullName { get; set; }
    public bool IsActive { get; set; } = true;
}