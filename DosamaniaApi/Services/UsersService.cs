using Microsoft.Extensions.Options;
using DosamaniaApi.DTOs;
using DosamaniaApi.Models;
using DosamaniaApi.Options;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class UsersService : IUsersService
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly PosOptions _posOptions;

    public UsersService(
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        IOptions<PosOptions> posOptions)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _posOptions = posOptions.Value;
    }

    public async Task<List<UserDetailDto>> GetUsersAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        return users.Select(MapToDetailDto).ToList();
    }

    public async Task<ServiceResult<UserDetailDto>> GetUserByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user == null)
        {
            return ServiceResult<UserDetailDto>.NotFound($"User with ID {id} not found.");
        }

        return ServiceResult<UserDetailDto>.Success(MapToDetailDto(user));
    }

    public async Task<ServiceResult<UserDetailDto>> CreateUserAsync(CreateUserDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
        {
            return ServiceResult<UserDetailDto>.Failure("Username and password are required.");
        }

        var normalizedUsername = dto.Username.Trim();
        var exists = await _userRepository.UsernameExistsAsync(normalizedUsername, cancellationToken: cancellationToken);
        if (exists)
        {
            return ServiceResult<UserDetailDto>.Failure($"Username '{normalizedUsername}' is already taken.");
        }

        var validRoles = _posOptions.ValidRoles;
        var role = dto.Role?.Trim() ?? "Captain";
        if (!validRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
        {
            return ServiceResult<UserDetailDto>.Failure($"Invalid role '{role}'. Allowed roles: {string.Join(", ", validRoles)}");
        }

        var matchedRole = validRoles.First(r => r.Equals(role, StringComparison.OrdinalIgnoreCase));

        var newUser = new User
        {
            Username = normalizedUsername,
            Password = dto.Password.Trim(),
            Role = matchedRole,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _userRepository.AddAsync(newUser, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<UserDetailDto>.Success(MapToDetailDto(newUser));
    }

    public async Task<ServiceResult<UserDetailDto>> UpdateUserAsync(int id, UpdateUserDto dto, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user == null)
        {
            return ServiceResult<UserDetailDto>.NotFound($"User with ID {id} not found.");
        }

        if (!string.IsNullOrWhiteSpace(dto.Username))
        {
            var normalizedUsername = dto.Username.Trim();
            if (!normalizedUsername.Equals(user.Username, StringComparison.OrdinalIgnoreCase))
            {
                var exists = await _userRepository.UsernameExistsAsync(normalizedUsername, excludingUserId: id, cancellationToken: cancellationToken);
                if (exists)
                {
                    return ServiceResult<UserDetailDto>.Failure($"Username '{normalizedUsername}' is already taken.");
                }
                user.Username = normalizedUsername;
            }
        }

        if (!string.IsNullOrWhiteSpace(dto.Password))
        {
            user.Password = dto.Password.Trim();
        }

        if (!string.IsNullOrWhiteSpace(dto.Role))
        {
            var validRoles = _posOptions.ValidRoles;
            if (!validRoles.Contains(dto.Role.Trim(), StringComparer.OrdinalIgnoreCase))
            {
                return ServiceResult<UserDetailDto>.Failure($"Invalid role '{dto.Role}'. Allowed roles: {string.Join(", ", validRoles)}");
            }

            var matchedRole = validRoles.First(r => r.Equals(dto.Role.Trim(), StringComparison.OrdinalIgnoreCase));

            if (user.Role == "SuperAdmin" && matchedRole != "SuperAdmin")
            {
                var otherSuperAdmins = await _userRepository.CountByRoleAsync("SuperAdmin", activeOnly: true, excludingUserId: id, cancellationToken: cancellationToken);
                if (otherSuperAdmins == 0)
                {
                    return ServiceResult<UserDetailDto>.Failure("Cannot demote the only active SuperAdmin.");
                }
            }

            user.Role = matchedRole;
        }

        if (dto.IsActive.HasValue)
        {
            if (!dto.IsActive.Value && user.Role == "SuperAdmin")
            {
                var otherSuperAdmins = await _userRepository.CountByRoleAsync("SuperAdmin", activeOnly: true, excludingUserId: id, cancellationToken: cancellationToken);
                if (otherSuperAdmins == 0)
                {
                    return ServiceResult<UserDetailDto>.Failure("Cannot deactivate the only active SuperAdmin.");
                }
            }

            user.IsActive = dto.IsActive.Value;
        }

        await _userRepository.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<UserDetailDto>.Success(MapToDetailDto(user));
    }

    public async Task<ServiceResult<string>> DeleteUserAsync(int id, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(id, cancellationToken);
        if (user == null)
        {
            return ServiceResult<string>.NotFound($"User with ID {id} not found.");
        }

        if (user.Role == "SuperAdmin")
        {
            var totalSuperAdmins = await _userRepository.CountByRoleAsync("SuperAdmin", cancellationToken: cancellationToken);
            if (totalSuperAdmins <= 1)
            {
                return ServiceResult<string>.Failure("Cannot delete the only SuperAdmin account.");
            }
        }

        await _userRepository.DeleteAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return ServiceResult<string>.Success($"User '{user.Username}' deleted successfully.");
    }

    private static UserDetailDto MapToDetailDto(User user) => new()
    {
        Id = user.Id,
        Username = user.Username,
        Password = user.Password,
        Role = user.Role,
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt
    };
}
