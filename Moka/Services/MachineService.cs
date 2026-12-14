
using Microsoft.EntityFrameworkCore;
using Moka.Data;
using Moka.DTOs;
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
                        Notes = m.Notes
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
                    Notes = m.Notes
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

    }
}
