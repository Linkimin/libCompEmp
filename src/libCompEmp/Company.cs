namespace libCompEmp;

public class Company
{
    private string _name = string.Empty;
    internal RecordState State { get; } = new();

    public int Id { get; private set; }
    public string Name
    {
        get => _name;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("Введите название компании.", nameof(value));

            _name = value;
        }
    }

    public List<Employee> Employees { get; set; }

    public Company(string name, int id)
    {
        Name = name;
        Id = id;
        Employees = new List<Employee>();
    }
}
