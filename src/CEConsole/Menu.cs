using libCompEmp;

namespace CEConsole;

internal class Menu
{
    private readonly Repository _repository = AppContextInitializer.CreateRepository();

    public void Run()
    {
        while (true)
        {
            ViewUtils.PrintHeader("Менеджмент компаний и сотрудников");
            Console.WriteLine("1. Управление компаниями");
            Console.WriteLine("2. Управление сотрудниками");
            Console.WriteLine("3. Просмотр данных");
            Console.WriteLine("4. Очистка всех данных");
            Console.WriteLine("5. Выход");
            switch (ConsoleInput.ReadInt("Выберите пункт: "))
            {
                case 1:
                    ManageCompanies();
                    continue;
                case 2:
                    ManageEmployees();
                    continue;
                case 3:
                    ShowCompanies(true);
                    break;
                case 4:
                    ClearData();
                    break;
                case 5:
                    return;
                default:
                    ViewUtils.PrintError("Такого пункта нет.");
                    break;
            }
            ConsoleInput.Pause();
        }
    }

    private void ManageCompanies()
    {
        while (true)
        {
            ViewUtils.PrintHeader("Управление компаниями");
            Console.WriteLine("1. Добавить компанию");
            Console.WriteLine("2. Показать список компаний");
            Console.WriteLine("3. Обновить компанию");
            Console.WriteLine("4. Удалить компанию");
            Console.WriteLine("5. Назад");
            switch (ConsoleInput.ReadInt("Выберите пункт: "))
            {
                case 1:
                    AddCompany();
                    break;
                case 2:
                    ShowCompanies(false);
                    break;
                case 3:
                    UpdateCompany();
                    break;
                case 4:
                    RemoveCompany();
                    break;
                case 5:
                    return;
                default:
                    ViewUtils.PrintError("Такого пункта нет.");
                    break;
            }
            ConsoleInput.Pause();
        }
    }

    private void ManageEmployees()
    {
        while (true)
        {
            ViewUtils.PrintHeader("Управление сотрудниками");
            Console.WriteLine("1. Добавить сотрудника");
            Console.WriteLine("2. Показать сотрудников");
            Console.WriteLine("3. Обновить сотрудника");
            Console.WriteLine("4. Удалить сотрудника");
            Console.WriteLine("5. Назад");
            switch (ConsoleInput.ReadInt("Выберите пункт: "))
            {
                case 1:
                    AddEmployee();
                    break;
                case 2:
                    ShowEmployees();
                    break;
                case 3:
                    UpdateEmployee();
                    break;
                case 4:
                    RemoveEmployee();
                    break;
                case 5:
                    return;
                default:
                    ViewUtils.PrintError("Такого пункта нет.");
                    break;
            }
            ConsoleInput.Pause();
        }
    }

    private Company? SelectCompany()
    {
        int id = ConsoleInput.ReadInt("ID компании: ");
        var company = _repository.GetCompany(id);
        if (company == null)
            ViewUtils.PrintError("Компания не найдена.");
        return company;
    }

    private Employee? SelectEmployee(Company company)
    {
        int id = ConsoleInput.ReadInt("ID сотрудника: ");
        var employee = _repository.GetEmployee(id, company.Id);
        if (employee == null)
            ViewUtils.PrintError("Сотрудник не найден.");
        return employee;
    }

    private void AddCompany()
    {
        ViewUtils.PrintHeader("Добавить компанию");
        string name = ConsoleInput.ReadName("Название компании: ");
        var company = _repository.AddCompany(name);
        if (company == null)
            ViewUtils.PrintError("Не удалось добавить компанию.");
        else
            ViewUtils.PrintMessage($"Компания «{company.Name}» добавлена. ID: {company.Id}.");
    }

    private void UpdateCompany()
    {
        ViewUtils.PrintHeader("Обновить компанию");
        var company = SelectCompany();
        if (company == null)
            return;

        string name = ConsoleInput.ReadName($"Новое название для «{company.Name}»: ");
        _repository.UpdateCompany(new Company(name, company.Id));
        ViewUtils.PrintMessage($"Название компании изменено на «{name}».");
    }

    private void RemoveCompany()
    {
        ViewUtils.PrintHeader("Удалить компанию");
        var company = SelectCompany();
        if (company == null)
            return;

        if (!ConsoleInput.Confirm($"Удалить «{company.Name}» и её сотрудников?"))
        {
            ViewUtils.PrintMessage("Действие отменено.");
            return;
        }
        _repository.RemoveCompany(company);
        ViewUtils.PrintMessage("Компания удалена.");
    }

    private void AddEmployee()
    {
        ViewUtils.PrintHeader("Добавить сотрудника");
        var company = SelectCompany();
        if (company == null)
            return;

        string name = ConsoleInput.ReadName("Имя сотрудника: ");
        var employee = _repository.AddEmployee(name, company);
        if (employee == null)
            ViewUtils.PrintError("Не удалось добавить сотрудника.");
        else
            ViewUtils.PrintMessage($"Сотрудник {employee.Name} добавлен в «{company.Name}». ID: {employee.Id}.");
    }

    private void UpdateEmployee()
    {
        ViewUtils.PrintHeader("Обновить сотрудника");
        var company = SelectCompany();
        if (company == null)
            return;

        var employee = SelectEmployee(company);
        if (employee == null)
            return;

        string name = ConsoleInput.ReadName($"Новое имя для «{employee.Name}»: ");
        _repository.UpdateEmployee(new Employee(name, employee.Id, company), company);
        ViewUtils.PrintMessage($"Имя сотрудника изменено на «{name}».");
    }

    private void RemoveEmployee()
    {
        ViewUtils.PrintHeader("Удалить сотрудника");
        var company = SelectCompany();
        if (company == null)
            return;

        var employee = SelectEmployee(company);
        if (employee == null)
            return;

        if (!ConsoleInput.Confirm($"Удалить сотрудника «{employee.Name}»?"))
        {
            ViewUtils.PrintMessage("Действие отменено.");
            return;
        }
        _repository.RemoveEmployee(employee, company);
        ViewUtils.PrintMessage("Сотрудник удалён.");
    }

    private void ShowCompanies(bool withEmployees)
    {
        ViewUtils.PrintHeader(withEmployees ? "Просмотр данных" : "Список компаний");
        var companies = _repository.GetCompanies().ToList();
        ViewUtils.PrintMessage($"Всего компаний: {companies.Count}");
        foreach (var company in companies)
        {
            Console.WriteLine();
            ViewUtils.PrintCompanyInfo(company);
            if (withEmployees)
            {
                foreach (var employee in _repository.GetEmployees(company))
                    ViewUtils.PrintEmployeeInfo(employee);
            }
        }
    }

    private void ShowEmployees()
    {
        ViewUtils.PrintHeader("Сотрудники компании");
        var company = SelectCompany();
        if (company == null)
            return;

        ViewUtils.PrintCompanyInfo(company);
        foreach (var employee in _repository.GetEmployees(company))
            ViewUtils.PrintEmployeeInfo(employee);
    }

    private void ClearData()
    {
        ViewUtils.PrintHeader("Очистка всех данных");
        if (!ConsoleInput.Confirm("Удалить все компании и всех сотрудников?"))
        {
            ViewUtils.PrintMessage("Действие отменено.");
            return;
        }
        foreach (var company in _repository.GetCompanies().ToList())
            _repository.RemoveCompany(company);
        ViewUtils.PrintMessage("Все данные удалены.");
    }
}
