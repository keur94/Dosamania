using DosamaniaApi.DTOs;
using DosamaniaApi.Mapping;
using DosamaniaApi.Models;
using DosamaniaApi.Repositories.Interfaces;
using DosamaniaApi.Services.Interfaces;

namespace DosamaniaApi.Services;

public class UpiQrCodesService : IUpiQrCodesService
{
    private readonly IUpiQrCodeRepository _qrCodeRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPosRealtimeNotifier _notifier;

    public UpiQrCodesService(
        IUpiQrCodeRepository qrCodeRepository,
        IUnitOfWork unitOfWork,
        IPosRealtimeNotifier notifier)
    {
        _qrCodeRepository = qrCodeRepository;
        _unitOfWork = unitOfWork;
        _notifier = notifier;
    }

    public async Task<List<UpiQrCodeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var items = await _qrCodeRepository.GetAllAsync(cancellationToken);
        return items.Select(q => q.ToDto()).ToList();
    }

    public async Task<UpiQrCodeDto?> GetSelectedAsync(CancellationToken cancellationToken = default)
    {
        var selected = await _qrCodeRepository.GetSelectedActiveAsync(cancellationToken);
        return selected?.ToDto();
    }

    public async Task<ServiceResult<UpiQrCodeDto>> CreateAsync(CreateUpiQrCodeRequest request, CancellationToken cancellationToken = default)
    {
        var validationError = ValidateFields(request.Name, request.ImageUrl);
        if (validationError != null)
        {
            return ServiceResult<UpiQrCodeDto>.Failure(validationError);
        }

        var normalizedName = request.Name.Trim();
        var duplicate = await _qrCodeRepository.NameExistsAsync(normalizedName, cancellationToken: cancellationToken);
        if (duplicate)
        {
            return ServiceResult<UpiQrCodeDto>.Failure($"A UPI QR scanner named '{normalizedName}' already exists.");
        }

        var hasSelectedActive = await _qrCodeRepository.HasSelectedActiveAsync(cancellationToken);

        var shouldSelect = request.IsActive && (request.IsSelected || !hasSelectedActive);
        if (shouldSelect)
        {
            await ClearSelectionsAsync(excludingId: null, cancellationToken);
        }

        var now = DateTime.UtcNow;
        var entity = new UpiQrCode
        {
            Name = normalizedName,
            ImageUrl = request.ImageUrl.Trim(),
            IsActive = request.IsActive,
            IsSelected = shouldSelect,
            CreatedAt = now,
            UpdatedAt = now
        };

        await _qrCodeRepository.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync("UpiQrCodesUpdated", cancellationToken: cancellationToken);

        return ServiceResult<UpiQrCodeDto>.Success(entity.ToDto());
    }

    public async Task<ServiceResult<UpiQrCodeDto>> UpdateAsync(int id, UpdateUpiQrCodeRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _qrCodeRepository.GetByIdAsync(id, cancellationToken);
        if (entity == null)
        {
            return ServiceResult<UpiQrCodeDto>.NotFound("UPI QR scanner not found.");
        }

        var validationError = ValidateFields(request.Name, request.ImageUrl);
        if (validationError != null)
        {
            return ServiceResult<UpiQrCodeDto>.Failure(validationError);
        }

        var normalizedName = request.Name.Trim();
        var duplicate = await _qrCodeRepository.NameExistsAsync(normalizedName, excludingId: id, cancellationToken: cancellationToken);
        if (duplicate)
        {
            return ServiceResult<UpiQrCodeDto>.Failure($"A UPI QR scanner named '{normalizedName}' already exists.");
        }

        if (!request.IsActive && request.IsSelected == true)
        {
            return ServiceResult<UpiQrCodeDto>.Failure("An inactive UPI QR scanner cannot be selected.");
        }

        entity.Name = normalizedName;
        entity.ImageUrl = request.ImageUrl.Trim();
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        if (!request.IsActive)
        {
            entity.IsSelected = false;
        }
        else if (request.IsSelected == true)
        {
            await ClearSelectionsAsync(excludingId: id, cancellationToken);
            entity.IsSelected = true;
        }
        else if (request.IsSelected == false)
        {
            entity.IsSelected = false;
        }

        await _qrCodeRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync("UpiQrCodesUpdated", cancellationToken: cancellationToken);

        return ServiceResult<UpiQrCodeDto>.Success(entity.ToDto());
    }

    public async Task<ServiceResult<UpiQrCodeDto>> SetActiveAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _qrCodeRepository.GetByIdAsync(id, cancellationToken);
        if (entity == null)
        {
            return ServiceResult<UpiQrCodeDto>.NotFound("UPI QR scanner not found.");
        }

        entity.IsActive = isActive;
        if (!isActive)
        {
            entity.IsSelected = false;
        }
        entity.UpdatedAt = DateTime.UtcNow;

        await _qrCodeRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync("UpiQrCodesUpdated", cancellationToken: cancellationToken);

        return ServiceResult<UpiQrCodeDto>.Success(entity.ToDto());
    }

    public async Task<ServiceResult<UpiQrCodeDto>> SelectAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _qrCodeRepository.GetByIdAsync(id, cancellationToken);
        if (entity == null)
        {
            return ServiceResult<UpiQrCodeDto>.NotFound("UPI QR scanner not found.");
        }

        if (!entity.IsActive)
        {
            return ServiceResult<UpiQrCodeDto>.Failure("Only an active UPI QR scanner can be selected. Please activate it first.");
        }

        await ClearSelectionsAsync(excludingId: id, cancellationToken);
        entity.IsSelected = true;
        entity.UpdatedAt = DateTime.UtcNow;

        await _qrCodeRepository.UpdateAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync("UpiQrCodesUpdated", cancellationToken: cancellationToken);

        return ServiceResult<UpiQrCodeDto>.Success(entity.ToDto());
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _qrCodeRepository.GetByIdAsync(id, cancellationToken);
        if (entity == null)
        {
            return ServiceResult<bool>.NotFound("UPI QR scanner not found.");
        }

        await _qrCodeRepository.DeleteAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _notifier.NotifyAsync("UpiQrCodesUpdated", cancellationToken: cancellationToken);

        return ServiceResult<bool>.Success(true);
    }

    private async Task ClearSelectionsAsync(int? excludingId, CancellationToken cancellationToken)
    {
        var selected = await _qrCodeRepository.GetSelectedAsync(excludingId, cancellationToken);
        foreach (var item in selected)
        {
            item.IsSelected = false;
            item.UpdatedAt = DateTime.UtcNow;
        }
    }

    private static string? ValidateFields(string? name, string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "QR scanner name is required.";
        }

        if (name.Trim().Length > 120)
        {
            return "QR scanner name must be 120 characters or fewer.";
        }

        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return "QR code image is required.";
        }

        var trimmedImage = imageUrl.Trim();
        var isValidImage =
            trimmedImage.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase) ||
            trimmedImage.StartsWith("/", StringComparison.OrdinalIgnoreCase) ||
            trimmedImage.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            trimmedImage.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        if (!isValidImage)
        {
            return "QR code image must be a valid uploaded image or image URL.";
        }

        return null;
    }
}
