namespace libCompEmp;

public sealed class CEFactory : IDisposable
{
    private readonly Repository _repo;
    private bool _disposed;

    internal ApplicationContext Context => _repo.Context;

    public CEFactory(Repository repository)
    {
        _repo = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public Company CreateCompany(string companyName)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var companies = _repo.Context.Companies;
        int id = companies.Count == 0 ? 1 : checked(companies.Max(c => c.Id) + 1);
        var company = new Company(companyName, id);
        company.State.AttachTo(Context);
        companies.Add(company);
        return company;
    }

    public Employee? CreateEmployee(string employeeName, int companyId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var company = _repo.GetCompany(companyId);
        return CreateForCompany(employeeName, company);
    }

    public Employee? CreateEmployee(string employeeName, Company company)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return CreateForCompany(employeeName, _repo.FindCompany(company));
    }

    private Employee? CreateForCompany(string employeeName, Company? company)
    {
        if (company == null || string.IsNullOrWhiteSpace(employeeName))
            return null;

        var employees = company.Employees;
        int id = employees.Count == 0 ? 1 : checked(employees.Max(e => e.Id) + 1);
        var employee = new Employee(employeeName, id, company);
        employee.State.AttachTo(Context);
        employees.Add(employee);
        return employee;
    }

    public void Dispose()
    {
        _disposed = true;
    }
}
