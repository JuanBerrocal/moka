
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Moka.Data;
using Moka.DTOs;
using Moka.Exceptions;
using Moka.Import;
using Moka.Models;
using System.ComponentModel.DataAnnotations;

namespace Moka.Services
{
    public enum StoreDeletionResult
    {
        Deleted,
        NotFound,
        HasMachines,
        HasTransactions
    }

    public class StoreService
    {
        private readonly MokaDbContext _context;
        private readonly ILogger<StoreService> _logger;

        public StoreService(
            MokaDbContext context,
            ILogger<StoreService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/Stores
        public async Task<PagedResult<StoreDto>> GetStoresAsync(
            string? name,
            string? sapCode,
            string? tradeName,
            string? sort,
            string? direction,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            if (page < 1)
                throw new ValidationException(
                    "Page number must be 1 or greater.");

            if (pageSize < 1 || pageSize > 100)
                throw new ValidationException(
                    "Page size must be between 1 and 100.");

            _logger.LogInformation("Getting stores.");

            IQueryable<Store> query =
                _context.Stores.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(name))
            {
                name = name.Trim().ToUpperInvariant();

                query = query.Where(s => s.Name.ToUpper().Contains(name));
            }

            if (!string.IsNullOrWhiteSpace(sapCode))
            {
                sapCode = sapCode.Trim().ToUpperInvariant();

                query = query.Where(s =>
                    s.SapCode!.ToUpper().StartsWith(sapCode));
            }

            if (!string.IsNullOrWhiteSpace(tradeName))
            {
                tradeName = tradeName.Trim().ToUpperInvariant();

                query = query.Where(s =>
                    s.TradeName!.ToUpper().Contains(tradeName));
            }

            sort = sort?.Trim().ToLower() ?? "name";
            direction = direction?.Trim().ToLower() ?? "asc";

            query = (sort, direction) switch
            {
                ("sapcode", "desc") =>
                    query.OrderByDescending(s => s.SapCode),

                ("sapcode", _) =>
                    query.OrderBy(s => s.SapCode),

                ("id", "desc") =>
                    query.OrderByDescending(s => s.Id),

                ("id", _) =>
                    query.OrderBy(s => s.Id),

                ("tradename", "desc") =>
                    query.OrderByDescending(s => s.TradeName),

                ("tradename", _) =>
                    query.OrderBy(s => s.TradeName),

                (_, "desc") =>
                    query.OrderByDescending(s => s.Name),

                _ =>
                    query.OrderBy(s => s.Name)
            };

            int totalItems = await query.CountAsync(cancellationToken);

            long skip = ((long)page - 1) * pageSize;

            List<StoreDto> stores;

            if (skip > int.MaxValue)
            {
                stores = new List<StoreDto>();
            }
            else
            {
                stores = await query
                    .Skip((int)skip)
                    .Take(pageSize)
                    .Select(s => new StoreDto
                    {
                        Id = s.Id,
                        Name = s.Name,
                        SapCode = s.SapCode,
                        TradeName = s.TradeName,
                        Address = s.Address,
                        PostalCode = s.PostalCode,
                        City = s.City,
                        TaxId = s.TaxId,
                        Notes = s.Notes
                    })
                    .ToListAsync(cancellationToken);
            }

            return new PagedResult<StoreDto>
            {
                TotalItems = totalItems,
                Page = page,
                PageSize = pageSize,
                Items = stores
            };
        }

        // POST: api/Stores
        public async Task<StoreDto> CreateStoreAsync(
            CreateStoreDto storeDto,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Creating a new store.");

            var store = new Store
            {
                Name = storeDto.Name.Trim().ToUpper(),
                SapCode = storeDto.SapCode?.Trim().ToUpper(),
                TradeName = storeDto.TradeName?.Trim().ToUpper(),
                Address = storeDto.Address?.Trim().ToUpper(),
                PostalCode = storeDto.PostalCode?.Trim().ToUpper(),
                City = storeDto.City?.Trim().ToUpper(),
                TaxId = storeDto.TaxId?.Trim().ToUpper(),
                Notes = storeDto.Notes?.Trim()
            };

            _context.Stores.Add(store);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "New store {Name} created.", store.Name);

            return MapToDto(store);
        }

        // POST: api/Stores/import
        public async Task<object?> ImportStoresAsync(IFormFile file)
        {
            var importer = new StoreImportService(_context);

            return await importer.ImportAsync(file);
        }

        // GET: api/Stores/{id}
        public async Task<StoreDto?> GetStoreByIdAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation("Getting store {StoreId}.", id);

            var store = await _context.Stores
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    s => s.Id == id,
                    cancellationToken);

            return store == null ? null : MapToDto(store);
        }

        // PUT: api/Stores/{id}
        public async Task<bool> UpdateStoreAsync(
            int id,
            UpdateStoreDto updatedStoreDto,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Updating store {StoreId}.", id);

            var store = await _context.Stores.FindAsync(
                new object[] { id },
                cancellationToken);

            if (store == null)
                return false;

            store.Name = updatedStoreDto.Name.Trim().ToUpper();
            store.SapCode = updatedStoreDto.SapCode?.Trim().ToUpper();
            store.TradeName = updatedStoreDto.TradeName?.Trim().ToUpper();
            store.Address = updatedStoreDto.Address?.Trim().ToUpper();
            store.PostalCode = updatedStoreDto.PostalCode?.Trim().ToUpper();
            store.City = updatedStoreDto.City?.Trim().ToUpper();
            store.TaxId = updatedStoreDto.TaxId?.Trim().ToUpper();
            store.Notes = updatedStoreDto.Notes?.Trim();

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Store {StoreId} updated.", id);

            return true;
        }

        // DELETE: api/Stores/{id}
        public async Task<StoreDeletionResult> DeleteStoreAsync(
            int id,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Deleting store {StoreId}.", id);

            if (id <= 0)
                throw new ValidationException("Invalid store ID.");

            var store = await _context.Stores.FindAsync(
                new object[] { id },
                cancellationToken);

            if (store == null)
            {
                _logger.LogWarning(
                    "Store {StoreId} to be deleted not found.", id);

                return StoreDeletionResult.NotFound;
            }

            var hasMachines = await _context.Machines
                .AnyAsync(
                    m => m.StoreId == id,
                    cancellationToken);

            if (hasMachines)
                return StoreDeletionResult.HasMachines;

            var hasTransactions = await _context.Transactions
                .AnyAsync(
                    t => t.OriginId == id || t.DestinationId == id,
                    cancellationToken);

            if (hasTransactions)
                return StoreDeletionResult.HasTransactions;

            _context.Stores.Remove(store);

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Store {StoreId} deleted.", id);

            return StoreDeletionResult.Deleted;
        }

        // GET: api/Stores/{id}/machines
        public async Task<List<MachineDto>> GetMachinesByStoreIdAsync(
            int storeId,
            CancellationToken cancellationToken = default)
        {
            if (storeId <= 0)
                throw new ValidationException("Invalid store ID.");

            var storeExists = await _context.Stores
                .AnyAsync(
                    s => s.Id == storeId,
                    cancellationToken);

            if (!storeExists)
                throw new NotFoundException("Store not found.");

            var machines = await _context.Machines
                .AsNoTracking()
                .Where(m => m.StoreId == storeId)
                .OrderBy(m => m.Id)
                .Select(m => new MachineDto
                {
                    Id = m.Id,
                    StoreId = m.StoreId

                    // Add the remaining properties from your MachineDto.
                })
                .ToListAsync(cancellationToken);

            return machines;
        }

        private static StoreDto MapToDto(Store store)
        {
            return new StoreDto
            {
                Id = store.Id,
                Name = store.Name,
                SapCode = store.SapCode,
                TradeName = store.TradeName,
                Address = store.Address,
                PostalCode = store.PostalCode,
                City = store.City,
                TaxId = store.TaxId,
                Notes = store.Notes
            };
        }
    }
}
