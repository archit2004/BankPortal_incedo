namespace BankPortal.Application.Admin;

public interface IStatementStore
{
    // Saves a CSV and returns a temporary download link.
    Task<string> SaveAsync(string key, string csv, CancellationToken ct);
}