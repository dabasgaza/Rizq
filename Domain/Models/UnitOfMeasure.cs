using PropertyChanged;

namespace Domain.Models;

[AddINotifyPropertyChangedInterface]
public class UnitOfMeasure
{
    public int Id { get; set; }
    public string Name { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}