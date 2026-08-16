using SimpleOfflineGarageCRM.Application.DTOs;

namespace SimpleOfflineGarageCRM.Application.Interfaces;

/// <summary>
/// Global search across customers, vehicles, and invoices.
/// Used by the search bar in the main window header.
/// </summary>
public interface ISearchService
{
    Task<IReadOnlyList<SearchResultDto>> SearchAsync(string query);
}
