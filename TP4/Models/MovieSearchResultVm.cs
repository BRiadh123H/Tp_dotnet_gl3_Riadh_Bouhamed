namespace TP4.Models;

public class MovieSearchResultVm
{
    public IReadOnlyList<MovieListItemVm> Movies { get; set; } = Array.Empty<MovieListItemVm>();
    public IReadOnlyList<Genre> Genres { get; set; } = Array.Empty<Genre>();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; }
    public int? GenreId { get; set; }
    public string? Keyword { get; set; }
    public bool OnlyAvailable { get; set; }
    public string GeneratedSql { get; set; } = string.Empty;
    public string PrematureMaterializationSql { get; set; } = string.Empty;
}
