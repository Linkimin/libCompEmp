using System.Collections.ObjectModel;

namespace libCompEmp;

public sealed class ApplicationContext : IDisposable
{
    private readonly ObservableCollection<Company> _companies;
    private bool _disposed;

    public ObservableCollection<Company> Companies
    {
        get
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            return _companies;
        }
    }

    public ApplicationContext()
    {
        _companies = new ObservableCollection<Company>();
    }

    public void Dispose()
    {
        _disposed = true;
    }
}
