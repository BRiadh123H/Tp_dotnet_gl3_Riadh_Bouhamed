namespace TP4.Models;

public class MovieListItemVm
{
    public int Id { get; set; }
    public int GenreId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string GenreName { get; set; } = string.Empty;
    public bool IsAvailable { get; set; }
}
