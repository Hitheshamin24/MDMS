
using MDMS.Application.DTOs.Auth;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace MDMS.Infrastructure.Identity;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IConfiguration _configuration;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IJwtTokenService jwtTokenService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _jwtTokenService = jwtTokenService;
        _configuration = configuration;
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        var identityUser = await _userManager.FindByEmailAsync(request.Email);

        if (identityUser is null)
            return null;

        var domainUser = await _context.DomainUsers
            .FirstOrDefaultAsync(u => u.Id == identityUser.DomainUserId);

        if (domainUser is null || domainUser.Status != UserStatus.Active)
            return null;

        var result = await _signInManager.CheckPasswordSignInAsync(
            identityUser,
            request.Password,
            lockoutOnFailure: true
        );

        if (!result.Succeeded)
            return null;

        var accessToken = _jwtTokenService.GenerateAccessToken(domainUser);

        var expirationMinutes = int.Parse(
            _configuration["Jwt:AccessTokenExpirationMinutes"] ?? "15"
        );

        return new LoginResponse
        {
            AccessToken = accessToken,
            ExpiresAt = DateTime.UtcNow.AddMinutes(expirationMinutes),
            UserId = domainUser.Id,
            FullName = domainUser.FullName,
            Email = domainUser.Email,
            Role = domainUser.Role.ToString(),
            ZoneId = domainUser.ZoneId
        };
    }
}
