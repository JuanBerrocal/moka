
using Microsoft.EntityFrameworkCore;
using Moka.Data;
using Moka.DTOs;
using Moka.Exceptions;
using Moka.Models;
using Moka.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace Moka.Services
{
    public class MachineService
    {
        private readonly MokaDbContext _context;
        private readonly ILogger<MachineService> _logger;

        public MachineService(
            MokaDbContext context,
            ILogger<MachineService> logger)
        {
            _context = context;
            _logger = logger;
        }


        public async Task<PagedResult<MachineDto>> GetMachinesAsync(
            MachineQueryDto filters,
            CancellationToken cancellationToken = default)
        {
            if (filters == null)
                throw new ValidationException("Filters cannot be null.");

            if (filters.Page < 1)
                throw new ValidationException("Page must be greater than zero.");

            if (filters.PageSize < 1 || filters.PageSize > 100)
                throw new ValidationException("PageSize must be between 1 and 100.");

            if (filters.StoreId.HasValue && filters.StoreId.Value <= 0)
                throw new ValidationException("StoreId must be greater than zero.");

            if (filters.Type.HasValue &&
                !Enum.IsDefined(typeof(MachineType), filters.Type.Value))
                throw new ValidationException("Invalid machine type.");

            if (filters.State.HasValue &&
                !Enum.IsDefined(typeof(MachineState), filters.State.Value))
                throw new ValidationException("Invalid machine state.");

            if (filters.PurchaseDateFrom.HasValue &&
                filters.PurchaseDateTo.HasValue &&
                filters.PurchaseDateFrom > filters.PurchaseDateTo)
                throw new ValidationException(
                    "PurchaseDateFrom cannot be later than PurchaseDateTo.");

            var query = _context.Machines.AsNoTracking();

            // Text filters
            if (!string.IsNullOrWhiteSpace(filters.Model))
            {
                var model = filters.Model.Trim().ToUpperInvariant();
                query = query.Where(m => m.Model.ToUpper().Contains(model));
            }

            if (!string.IsNullOrWhiteSpace(filters.Serial))
            {
                var serial = filters.Serial.Trim().ToUpperInvariant();
                query = query.Where(m =>
                    m.Serial != null && m.Serial.ToUpper().Contains(serial));
            }

            if (!string.IsNullOrWhiteSpace(filters.SapCode))
            {
                var sapCode = filters.SapCode.Trim().ToUpperInvariant();
                query = query.Where(m =>
                    m.SapCode != null && m.SapCode.ToUpper().StartsWith(sapCode));
            }

            if (!string.IsNullOrWhiteSpace(filters.Asset))
            {
                var asset = filters.Asset.Trim().ToUpperInvariant();
                query = query.Where(m =>
                    m.Asset != null && m.Asset.ToUpper().Contains(asset));
            }

            if (!string.IsNullOrWhiteSpace(filters.Assignment))
            {
                var assignment = filters.Assignment.Trim().ToUpperInvariant();
                query = query.Where(m =>
                    m.Assignment != null &&
                    m.Assignment.ToUpper().Contains(assignment));
            }

            // Enum filters
            if (filters.Type.HasValue)
                query = query.Where(m => m.Type == filters.Type.Value);

            if (filters.State.HasValue)
                query = query.Where(m => m.State == filters.State.Value);

            // Other filters
            if (filters.StoreId.HasValue)
                query = query.Where(m => m.StoreId == filters.StoreId.Value);

            if (filters.IsExternal.HasValue)
                query = query.Where(m => m.IsExternal == filters.IsExternal.Value);

            // Purchase date filters
            if (filters.PurchaseDateFrom.HasValue)
                query = query.Where(m =>
                    m.PurchaseDate >= filters.PurchaseDateFrom.Value);

            if (filters.PurchaseDateTo.HasValue)
                query = query.Where(m =>
                    m.PurchaseDate <= filters.PurchaseDateTo.Value);

            // Count before pagination
            var totalItems = await query.CountAsync(cancellationToken);

            // Sorting
            var sortBy = filters.SortBy?.Trim().ToLowerInvariant();

            IOrderedQueryable<Machine> orderedQuery = sortBy switch
            {
                "model" => filters.SortDescending
                    ? query.OrderByDescending(m => m.Model)
                    : query.OrderBy(m => m.Model),

                "serial" => filters.SortDescending
                    ? query.OrderByDescending(m => m.Serial)
                    : query.OrderBy(m => m.Serial),

                "sapcode" => filters.SortDescending
                    ? query.OrderByDescending(m => m.SapCode)
                    : query.OrderBy(m => m.SapCode),

                "asset" => filters.SortDescending
                    ? query.OrderByDescending(m => m.Asset)
                    : query.OrderBy(m => m.Asset),

                "type" => filters.SortDescending
                    ? query.OrderByDescending(m => m.Type)
                    : query.OrderBy(m => m.Type),

                "purchasedate" => filters.SortDescending
                    ? query.OrderByDescending(m => m.PurchaseDate)
                    : query.OrderBy(m => m.PurchaseDate),

                "state" => filters.SortDescending
                    ? query.OrderByDescending(m => m.State)
                    : query.OrderBy(m => m.State),

                "storeid" => filters.SortDescending
                    ? query.OrderByDescending(m => m.StoreId)
                    : query.OrderBy(m => m.StoreId),

                _ => filters.SortDescending
                    ? query.OrderByDescending(m => m.Id)
                    : query.OrderBy(m => m.Id)
            };

            if (sortBy != "id")
                orderedQuery = orderedQuery.ThenBy(m => m.Id);

            // Pagination
            var skip = (long)(filters.Page - 1) * filters.PageSize;

            var machines = skip > int.MaxValue
                ? new List<MachineDto>()
                : await orderedQuery
                    .Skip((int)skip)
                    .Take(filters.PageSize)
                    .Select(m => new MachineDto
                    {
                        Id = m.Id,
                        Model = m.Model,
                        Serial = m.Serial,
                        SapCode = m.SapCode,
                        Asset = m.Asset,
                        Type = m.Type,
                        PurchaseDate = m.PurchaseDate,
                        State = m.State,
                        StoreId = m.StoreId,
                        Assignment = m.Assignment,
                        IsExternal = m.IsExternal,
                        Notes = m.Notes,
                        RowVersion = m.RowVersion
                    })
                    .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Retrieved {Count} machines. Page {Page}, PageSize {PageSize}.",
                machines.Count,
                filters.Page,
                filters.PageSize);

            return new PagedResult<MachineDto>
            {
                TotalItems = totalItems,
                Page = filters.Page,
                PageSize = filters.PageSize,
                Items = machines
            };
        }

        public async Task<MachineDto?> GetMachineByIdAsync(
    int id,
    CancellationToken cancellationToken = default)
        {
            if (id <= 0)
                throw new ValidationException("Machine ID must be greater than zero.");

            var machine = await _context.Machines
                .AsNoTracking()
                .Where(m => m.Id == id)
                .Select(m => new MachineDto
                {
                    Id = m.Id,
                    Model = m.Model,
                    Serial = m.Serial,
                    SapCode = m.SapCode,
                    Asset = m.Asset,
                    Type = m.Type,
                    PurchaseDate = m.PurchaseDate,
                    State = m.State,
                    StoreId = m.StoreId,
                    Assignment = m.Assignment,
                    IsExternal = m.IsExternal,
                    Notes = m.Notes,
                    RowVersion = m.RowVersion
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (machine == null)
            {
                _logger.LogWarning(
                    "Machine with ID {MachineId} was not found.",
                    id);

                return null;
            }

            _logger.LogInformation(
                "Machine with ID {MachineId} retrieved successfully.",
                id);

            return machine;
        }

        public async Task<MachineDto> CreateMachineAsync(
    CreateMachineDto dto,
    CancellationToken cancellationToken = default)
        {
            if (dto == null)
                throw new ValidationException("Machine data cannot be null.");

            if (string.IsNullOrWhiteSpace(dto.Model))
                throw new ValidationException("Machine model is required.");

            if (dto.StoreId <= 0)
                throw new ValidationException("StoreId must be greater than zero.");

            var storeExists = await _context.Stores
                .AnyAsync(s => s.Id == dto.StoreId, cancellationToken);

            if (!storeExists)
                throw new ValidationException(
                    $"Store with ID {dto.StoreId} does not exist.");

            if (!Enum.IsDefined(typeof(MachineType), dto.Type))
                throw new ValidationException("Invalid machine type.");

            if (!Enum.IsDefined(typeof(MachineState), dto.State))
                throw new ValidationException("Invalid machine state.");

            var machine = new Machine
            {
                Model = dto.Model.Trim().ToUpperInvariant(),
                Serial = NormalizeUpper(dto.Serial),
                SapCode = NormalizeUpper(dto.SapCode),
                Asset = NormalizeUpper(dto.Asset),
                Type = dto.Type,
                PurchaseDate = dto.PurchaseDate,
                State = dto.State,
                StoreId = dto.StoreId,
                Assignment = NormalizeUpper(dto.Assignment),
                IsExternal = dto.IsExternal,
                Notes = dto.Notes?.Trim()
            };

            _context.Machines.Add(machine);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Machine {MachineId} created successfully.",
                machine.Id);

            return new MachineDto
            {
                Id = machine.Id,
                Model = machine.Model,
                Serial = machine.Serial,
                SapCode = machine.SapCode,
                Asset = machine.Asset,
                Type = machine.Type,
                PurchaseDate = machine.PurchaseDate,
                State = machine.State,
                StoreId = machine.StoreId,
                Assignment = machine.Assignment,
                IsExternal = machine.IsExternal,
                Notes = machine.Notes,
                RowVersion = machine.RowVersion
            };
        }

        public async Task UpdateMachineAsync(
        int id,
        UpdateMachineDto dto,
        CancellationToken cancellationToken = default)
        {
            if (id <= 0)
                throw new ValidationException("Machine ID must be greater than zero.");

            if (dto == null)
                throw new ValidationException("Machine data cannot be null.");

            if (string.IsNullOrWhiteSpace(dto.Model))
                throw new ValidationException("Machine model is required.");

            if (!Enum.IsDefined(typeof(MachineType), dto.Type))
                throw new ValidationException("Invalid machine type.");

            if (!Enum.IsDefined(typeof(MachineState), dto.State))
                throw new ValidationException("Invalid machine state.");

            var machine = await _context.Machines
                .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

            if (machine == null)
            {
                throw new NotFoundException(
                    $"Machine with ID {id} was not found.");
            }

            // Checks for concurrency using RowVersion
            _context.Entry(machine).Property(m => m.RowVersion).OriginalValue = dto.RowVersion;

            machine.Model = dto.Model.Trim().ToUpperInvariant();
            machine.Serial = NormalizeUpper(dto.Serial);
            machine.SapCode = NormalizeUpper(dto.SapCode);
            machine.Asset = NormalizeUpper(dto.Asset);
            machine.Type = dto.Type;
            machine.PurchaseDate = dto.PurchaseDate;
            machine.State = dto.State;
            machine.Assignment = NormalizeUpper(dto.Assignment);
            machine.IsExternal = dto.IsExternal;
            machine.Notes = dto.Notes?.Trim();

            // StoreId is intentionally not modified.

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Machine {MachineId} updated successfully.",
                id);
        }

        public async Task DeleteMachineAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            if (id <= 0)
            {
                throw new ValidationException(
                    "Machine ID must be greater than zero.");
            }

            var machine = await _context.Machines
                .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

            if (machine == null)
            {
                throw new NotFoundException(
                    $"Machine with ID {id} was not found.");
            }

            var hasTransactions = await _context.TransactionLines
                .AnyAsync(tl => tl.MachineId == id, cancellationToken);

            if (hasTransactions)
            {
                throw new ConflictException(
                    $"Machine with ID {id} cannot be deleted because it has transaction history.");
            }

            _context.Machines.Remove(machine);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Machine {MachineId} deleted successfully.",
                id);
        }

        public async Task<List<MachineDto>> GetMachinesByStoreIdAsync(
    int storeId,
    CancellationToken cancellationToken = default)
        {
            if (storeId <= 0)
            {
                throw new ValidationException(
                    "Store ID must be greater than zero.");
            }

            var storeExists = await _context.Stores
                .AnyAsync(s => s.Id == storeId, cancellationToken);

            if (!storeExists)
            {
                throw new NotFoundException(
                    $"Store with ID {storeId} was not found.");
            }

            var machines = await _context.Machines
                .AsNoTracking()
                .Where(m => m.StoreId == storeId)
                .OrderBy(m => m.Id)
                .Select(m => new MachineDto
                {
                    Id = m.Id,
                    Model = m.Model,
                    Serial = m.Serial,
                    SapCode = m.SapCode,
                    Asset = m.Asset,
                    Type = m.Type,
                    PurchaseDate = m.PurchaseDate,
                    State = m.State,
                    StoreId = m.StoreId,
                    Assignment = m.Assignment,
                    IsExternal = m.IsExternal,
                    Notes = m.Notes,
                    RowVersion = m.RowVersion
                })
                .ToListAsync(cancellationToken);

            _logger.LogInformation(
                "Retrieved {MachineCount} machines for store {StoreId}.",
                machines.Count,
                storeId);

            return machines;
        }

        private static string? NormalizeUpper(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? null
                : value.Trim().ToUpperInvariant();
        }
    }
    
}
