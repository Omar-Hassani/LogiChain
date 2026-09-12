using LogiChain.Models;

namespace LogiChain.Interfaces
{
    public interface IShipmentRepository : IGenericRepository<Shipment>
    {
        // استعلام متقدم لجلب تفاصيل الرحلة كاملة مع السائق والمستودع واللوغز
        Task<Shipment?> GetShipmentWithFullDetailsAsync(string trackingNumber);

        // جلب الشحنات النشطة التابعة لشركة معينة (Multi-Tenancy)
        Task<IEnumerable<Shipment>> GetActiveShipmentsByCompanyAsync(int companyId);
    }
}