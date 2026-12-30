using FarmShare.Data;
using FarmShare.Models;
using FarmShare.Enums;
using FarmShare.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FarmShare.Repositories
{
    public class EquipmentRepository{
        private readonly ApplicationDbContext _context;
        
        public EquipmentRepository(ApplicationDbContext context){
            _context=context;
        }
        
        //get Equipment By ProviderID
        public async Task<List<Equipment>> GetByProviderIdAsync(int providerID){
            return await _context.Equipment
                .AsNoTracking()
                .Where(e=>e.ProviderId==providerID)
                .ToListAsync();
        }

        //add Equipment
        public async Task<Equipment> AddAsync(Equipment equipment){
            _context.Equipment.Add(equipment);
            await _context.SaveChangesAsync();
            return equipment;
        }

        //Get Equipment By ID
        public async Task<Equipment?> GetByIdAsync(int id){
            return await _context.Equipment
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == id);
        }

        //Update Equipment
        public async Task SaveChangesAsync(){
            await _context.SaveChangesAsync();
        }

        //Delete Equipment
        public async Task DeleteAsync(Equipment equipment){
            _context.Equipment.Remove(equipment);
            await _context.SaveChangesAsync();
        }

        //Has Booking History
        public async Task<bool> HasBookingHistoryAsync(int equipmentId){
            return await _context.Bookings
                .AnyAsync(b => b.EquipmentId == equipmentId);
        }

        //Has Active or Accepted Bookings
        public async Task<bool> HasActiveOrAcceptBookingAsync(int equipmentId){
            return await _context.Bookings.AnyAsync(b =>
            b.EquipmentId == equipmentId &&
            (b.Status == BookingStatus.Active ||
            b.Status == BookingStatus.Accepted));
        }

        //Get Provider Dashboard
        public async Task<ProviderDashboardVm> GetProviderDashboardAsync(int providerId){
            var equipmentCount = await _context.Equipment
                .CountAsync(e => e.ProviderId == providerId);

            var pendingRequests = await _context.Bookings
                .CountAsync(b =>
                    b.Equipment.ProviderId == providerId &&
                    b.Status == BookingStatus.Pending);

            var activeRentals = await _context.Bookings
                .CountAsync(b =>
                    b.Equipment.ProviderId == providerId &&
                    b.Status == BookingStatus.Active);

            var completedRevenue = await _context.Payments
                .Where(p =>
                    p.Booking.Equipment.ProviderId == providerId &&
                    p.Booking.Status == BookingStatus.Completed &&
                    p.Status == PaymentStatus.Paid)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            return new ProviderDashboardVm
            {
                EquipmentCount = equipmentCount,
                PendingRequests = pendingRequests,
                ActiveRentals = activeRentals,
                CompletedRevenue = completedRevenue
            };
        }

        //Transaction Method
        public async Task<IDbContextTransaction> BeginTransactionAsync(){
            return await _context.Database.BeginTransactionAsync();
        }

        //Provider Lock Method
        public async Task<User?> LockProviderAsync(int providerId){
            if (_context.Database.CurrentTransaction == null){
                throw new InvalidOperationException(
                    "An active transaction is required.");
            }

            var providers = await _context.Users
                .FromSqlInterpolated(
                    $"SELECT * FROM `Users` WHERE `Id` = {providerId} FOR UPDATE")
                .AsNoTracking()
                .ToListAsync();

            return providers.SingleOrDefault();
        }

        //Equipment Lock Method
        public async Task<Equipment?> LockEquipmentForUpdateAsync(int equipmentId){
            if (_context.Database.CurrentTransaction == null){
                throw new InvalidOperationException(
                    "An active transaction is required.");
            }

            var equipment = await _context.Equipment
                .FromSqlInterpolated(
                    $"SELECT * FROM `Equipment` WHERE `Id` = {equipmentId} FOR UPDATE")
                .AsTracking()
                .ToListAsync();

            return equipment.SingleOrDefault();
        }

        public async Task<bool> HasActiveOrAcceptedBookingsAsync(int equipmentId)
        {
            return await _context.Bookings.AnyAsync(b =>
                b.EquipmentId == equipmentId &&
                (b.Status == BookingStatus.Active ||
                 b.Status == BookingStatus.Accepted));
        }
    }
}
