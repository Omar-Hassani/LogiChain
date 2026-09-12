using Microsoft.AspNetCore.SignalR;

namespace LogiChain.Hubs
{
    public class TrackingHub : Hub
    {
        // 1. دالة يناديها السائق من هاتفه أو حسابه لإرسال موقعه اللحظي لشحنة معينة
        public async Task SendLocationUpdate(string trackingNumber, double latitude, double longitude, string status)
        {
            // نقوم ببث الإحداثيات لجميع المتصفحين الذين يراقبون هذه الشحنة حالياً بالوقت الفعلي
            await Clients.Group(trackingNumber).SendAsync("ReceiveLocationUpdate", latitude, longitude, status);
        }

        // 2. دالة تجعل العميل ينضم إلى "مجموعة" خاصة برقم تتبعه لكي لا تصل إليه تحديثات شحنات أخرى
        public async Task JoinShipmentTracking(string trackingNumber)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, trackingNumber);
        }

        // 3. دالة لمغادرة المجموعة عند إغلاق صفحة التتبع
        public async Task LeaveShipmentTracking(string trackingNumber)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, trackingNumber);
        }
    }
}