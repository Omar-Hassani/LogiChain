using Microsoft.Extensions.Caching.Memory;
using QRCoder;

namespace LogiChain.Services
{
    public interface IQrCodeService
    {
        byte[] GeneratePng(string content, int pixelsPerModule = 10);
    }

    // QR codes are generated on demand (and cached) instead of being written to wwwroot,
    // so they always point at the current host and need no disk storage.
    public class QrCodeService : IQrCodeService
    {
        private readonly IMemoryCache _cache;

        public QrCodeService(IMemoryCache cache) => _cache = cache;

        public byte[] GeneratePng(string content, int pixelsPerModule = 10)
        {
            return _cache.GetOrCreate($"qr:{pixelsPerModule}:{content}", entry =>
            {
                entry.SlidingExpiration = TimeSpan.FromHours(1);
                entry.Size = 1;
                using var generator = new QRCodeGenerator();
                using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
                using var png = new PngByteQRCode(data);
                return png.GetGraphic(pixelsPerModule);
            })!;
        }
    }
}
