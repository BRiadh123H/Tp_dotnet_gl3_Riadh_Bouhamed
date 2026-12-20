using Microsoft.AspNetCore.Identity;
using TP4.Models;

namespace TP4.Services;

public class IdentitySeedService : IIdentitySeedService
{
    private static readonly string[] Roles = ["Admin", "Customer"];
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IdentitySeedService> _logger;

    public IdentitySeedService(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger<IdentitySeedService> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        foreach (var role in Roles)
        {
            if (await _roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var roleResult = await _roleManager.CreateAsync(new IdentityRole(role));
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Impossible de créer le rôle {role}: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
            }
        }

        var adminEmail = _configuration["AdminSeed:Email"];
        var adminPassword = _configuration["AdminSeed:Password"];
        if (string.IsNullOrWhiteSpace(adminEmail) && string.IsNullOrWhiteSpace(adminPassword))
        {
            _logger.LogWarning(
                "Les rôles Identity ont été créés, mais aucun administrateur n'a été initialisé. Configurez AdminSeed:Email et AdminSeed:Password dans User Secrets ou l'environnement.");
            return;
        }

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            throw new InvalidOperationException(
                "AdminSeed:Email et AdminSeed:Password doivent être définis ensemble.");
        }

        var admin = await _userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true
            };
            var userResult = await _userManager.CreateAsync(admin, adminPassword);
            if (!userResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Impossible de créer l'administrateur: {string.Join("; ", userResult.Errors.Select(error => error.Description))}");
            }
        }

        if (!await _userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await _userManager.AddToRoleAsync(admin, "Admin");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Impossible d'attribuer le rôle Admin: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
            }
        }
    }
}
