namespace TP4.Services;

public interface IIdentitySeedService
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}
