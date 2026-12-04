using PW_Q4_2026_Backend_760.Constants;
using PW_Q4_2026_Backend_760.DTOs;
using PW_Q4_2026_Backend_760.Infrastructure;
using PW_Q4_2026_Backend_760.Models;

namespace PW_Q4_2026_Backend_760.Services;

public class AuthService
{
    private readonly FirebaseAuthService _firebaseAuth;
    private readonly UserService _users;
    private readonly TokenService _tokens;
    private readonly FirebaseService _firebase;

    public AuthService(FirebaseAuthService firebaseAuth, UserService users, TokenService tokens, FirebaseService firebase)
    {
        _firebaseAuth = firebaseAuth;
        _users = users;
        _tokens = tokens;
        _firebase = firebase;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        var uid = await _firebaseAuth.SignUpAsync(email, dto.Password);

        var user = new User
        {
            Id = uid,
            FullName = dto.FullName.Trim(),
            Email = email,
            Role = Roles.Estudiante,
            Career = Clean(dto.Career),
            AccountNumber = Clean(dto.AccountNumber)
        };
        await _users.SaveAsync(user);

        return BuildResponse(user);
    }

    public async Task<AuthResponseDto> RegisterCompanyAsync(RegisterCompanyDto dto)
    {
        var email = NormalizeEmail(dto.Email);
        var uid = await _firebaseAuth.SignUpAsync(email, dto.Password);

        var companyRef = _firebase.GetCollection(Collections.Companies).Document();
        var company = new Company
        {
            Id = companyRef.Id,
            Name = dto.CompanyName.Trim(),
            Description = Clean(dto.Description),
            ContactEmail = email,
            Phone = dto.Phone.Trim(),
            Address = Clean(dto.Address),
            OwnerUserId = uid,
            Status = CompanyStatus.Pendiente
        };
        await companyRef.SetAsync(company);

        var user = new User
        {
            Id = uid,
            FullName = dto.FullName.Trim(),
            Email = email,
            Role = Roles.Empresa,
            CompanyId = company.Id
        };
        await _users.SaveAsync(user);

        return BuildResponse(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var uid = await _firebaseAuth.SignInAsync(NormalizeEmail(dto.Email), dto.Password);

        var user = await _users.GetByIdAsync(uid)
                   ?? throw AppException.Unauthorized("El usuario no está registrado en el sistema.");

        if (!user.IsActive)
            throw AppException.Forbidden("La cuenta está desactivada. Contacte a la coordinación de prácticas.");

        return BuildResponse(user);
    }

    /// <summary>Emite un token nuevo con el usuario ya autenticado (mantener la sesión activa).</summary>
    public async Task<AuthResponseDto> RefreshAsync(string userId)
    {
        var user = await _users.GetByIdAsync(userId)
                   ?? throw AppException.Unauthorized("El usuario ya no existe.");

        if (!user.IsActive)
            throw AppException.Forbidden("La cuenta está desactivada. Contacte a la coordinación de prácticas.");

        return BuildResponse(user);
    }

    public async Task<UserDto> GetProfileAsync(string userId) =>
        UserDto.From(await _users.GetOrThrowAsync(userId));

    public Task ForgotPasswordAsync(string email) =>
        _firebaseAuth.SendPasswordResetAsync(NormalizeEmail(email));

    private AuthResponseDto BuildResponse(User user)
    {
        var (token, expiresAt) = _tokens.CreateToken(user);
        return new AuthResponseDto
        {
            Token = token,
            ExpiresAt = expiresAt,
            User = UserDto.From(user)
        };
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
