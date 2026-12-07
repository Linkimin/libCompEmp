namespace libCompEmp;

public class Employee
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
                throw new ArgumentException("Введите имя сотрудника.", nameof(value));

            _name = value;
        }
    }

    public int CompanyId { get; set; }
    public Company? Company { get; set; }

    public Employee(string name, int id, int companyId)
    {
        Name = name;
        Id = id;
        CompanyId = companyId;
    }

    public Employee(string name, int id, Company company)
        : this(name, id, company?.Id ?? throw new ArgumentNullException(nameof(company)))
    {
        Company = company;
    }
}
