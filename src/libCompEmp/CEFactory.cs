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
        companies.Add(company);
        return company;
    }

    public Employee? CreateEmployee(string employeeName, int companyId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var company = _repo.GetCompany(companyId);
        if (company == null || string.IsNullOrWhiteSpace(employeeName))
            return null;

        var employees = company.Employees;
        int id = employees.Count == 0 ? 1 : checked(employees.Max(e => e.Id) + 1);
        var employee = new Employee(employeeName, id, company);
        employees.Add(employee);
        return employee;
    }

    public Employee? CreateEmployee(string employeeName, Company company)
    {
        return CreateEmployee(employeeName, company?.Id ?? 0);
    }

    public void Dispose()
    {
        _disposed = true;
    }
}
