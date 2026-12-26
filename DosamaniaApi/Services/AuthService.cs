using DosamaniaApi.DTOs;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IJwtTokenService _jwtTokenService;

    public AuthService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<ServiceResult<LoginResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        {
            return ServiceResult<LoginResponseDto>.Failure("Username and password are required.");
        }

        var normalizedUsername = request.Username.Trim();
        var user = await _userRepository.GetByUsernameAsync(normalizedUsername, cancellationToken);

        if (user == null)
        {
            return ServiceResult<LoginResponseDto>.Unauthorized("Invalid username or password.");
        }

        if (!user.IsActive)
        {
            return ServiceResult<LoginResponseDto>.Unauthorized("Your account is deactivated. Please contact an administrator.");
        }

        if (!string.Equals(user.Password, request.Password.Trim(), StringComparison.Ordinal))
        {
            return ServiceResult<LoginResponseDto>.Unauthorized("Invalid username or password.");
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var token = _jwtTokenService.GenerateToken(user, out var expiresAt);

        return ServiceResult<LoginResponseDto>.Success(new LoginResponseDto
        {
            Token = token,
            User = new AuthUserDto
            {
                Id = user.Id,
                Username = user.Username,
                Role = user.Role
            },
            ExpiresAt = expiresAt
        });
    }

    public async Task<ServiceResult<UserDetailDto>> GetCurrentUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user == null || !user.IsActive)
        {
            return ServiceResult<UserDetailDto>.Unauthorized("User not found or inactive.");
        }

        return ServiceResult<UserDetailDto>.Success(new UserDetailDto
        {
            Id = user.Id,
            Username = user.Username,
            Role = user.Role,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            LastLoginAt = user.LastLoginAt
        });
    }
}
