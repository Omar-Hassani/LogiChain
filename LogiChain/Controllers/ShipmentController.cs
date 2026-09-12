using LogiChain.Interfaces;
using LogiChain.Models;
using LogiChain.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using QRCoder;
using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace LogiChain.Controllers
{
    [Authorize(Roles ="Admin,Dispatcher")] // تأمين الكونتولر بالكامل بحيث لا يدخله إلا المسجلون بالنظام
    public class ShipmentController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IEmailSenderService _emailSender; // 💡 إضافة الخدمة هنا

        public ShipmentController(IUnitOfWork unitOfWork, IWebHostEnvironment webHostEnvironment, IEmailSenderService emailSender)
        {
            _unitOfWork = unitOfWork;
            _webHostEnvironment = webHostEnvironment;
            _emailSender = emailSender; //  تعيين الخدمة
        }

        // 1. عرض جميع شحنات الشركة (تطبيق مبدأ الـ Multi-Tenancy مبدئياً)
        public async Task<IActionResult> Index()
        {
            // جلب الشحنات مع جداول المستودع والسائق المرتبطة بها
            var shipments = await _unitOfWork.Shipments.GetAllAsync();
            return View(shipments);
        }

        // 2. شاشة إنشاء شحنة جديدة (GET)
        public async Task<IActionResult> Create()
        {
            // تجهيز قوائم الشركات والمستودعات المتاحة لعرضها في الـ DropDownList
            var companies = await _unitOfWork.Companies.GetAllAsync();
            var warehouses = await _unitOfWork.Warehouses.GetAllAsync();

            ViewBag.CompanyId = new SelectList(companies, "Id", "Name");
            ViewBag.WarehouseId = new SelectList(warehouses, "Id", "Name");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Shipment shipment)
        {
            if (ModelState.IsValid)
            {
                // أ. إعدادات الشحنة
                shipment.TrackingNumber = "LC-" + Guid.NewGuid().ToString().Substring(0, 8).ToUpper();
                shipment.CreatedAt = DateTime.UtcNow;
                shipment.Status = ShipmentStatus.Created;

                // ب. توليد الـ QR Code (نفس كودك الحالي بدون تغيير)
                string qrCodeFileName = $"{shipment.TrackingNumber}.png";
                string uploadFolder = Path.Combine(_webHostEnvironment.WebRootPath, "qrCodes");
                if (!Directory.Exists(uploadFolder)) Directory.CreateDirectory(uploadFolder);
                string filePath = Path.Combine(uploadFolder, qrCodeFileName);

                using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
                {
                    string trackingUrl = $"{Request.Scheme}://{Request.Host}/Shipment/Track?trackingNumber={shipment.TrackingNumber}";
                    using (QRCodeData qrCodeData = qrGenerator.CreateQrCode(trackingUrl, QRCodeGenerator.ECCLevel.Q))
                    {
                        using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
                        {
                            byte[] qrCodeAsPngByteArr = qrCode.GetGraphic(20);
                            await System.IO.File.WriteAllBytesAsync(filePath, qrCodeAsPngByteArr);
                        }
                    }
                }
                shipment.QrCodePath = "/qrCodes/" + qrCodeFileName;

                // 1️⃣ خطوة الإصلاح: حفظ الشحنة أولاً ليتولد الـ Id الخاص بها في قاعدة البيانات
                await _unitOfWork.Shipments.AddAsync(shipment);
                await _unitOfWork.CompleteAsync(); // 🔥 تم توليد الـ Id هنا بنجاح!

                // 2️⃣ خطوة الإصلاح: الآن shipment.Id يحمل القيمة الحقيقية الصحيحة
                var firstLog = new ShipmentLog
                {
                    ShipmentId = shipment.Id, // القيمة هنا الآن مثلاً 1 أو 2 وليس 0
                    StatusUpdated = ShipmentStatus.Created,
                    Notes = "Shipment registered successfully into LogiChain system.",
                    Timestamp = DateTime.UtcNow
                };

                await _unitOfWork.ShipmentLogs.AddAsync(firstLog);
                await _unitOfWork.CompleteAsync(); // حفظ سجل التاريخ بنجاح

                return RedirectToAction(nameof(Index));
            }

            // إعادة تحميل القوائم في حال فشل الـ Validation
            var companies = await _unitOfWork.Companies.GetAllAsync();
            var warehouses = await _unitOfWork.Warehouses.GetAllAsync();
            ViewBag.CompanyId = new SelectList(companies, "Id", "Name", shipment.CompanyId);
            ViewBag.WarehouseId = new SelectList(warehouses, "Id", "Name", shipment.WarehouseId);

            return View(shipment);
        }

        // 4. شاشة التتبع العام للعملاء (لا تحتاج لتسجيل دخول Authorize)
        [AllowAnonymous]
        public async Task<IActionResult> Track(string trackingNumber)
        {
            if (string.IsNullOrEmpty(trackingNumber))
            {
                return View();
            }

            // جلب تفاصيل الشحنة كاملة مع الـ History (Logs) الخاص بها عبر المستودع المتخصص
            var shipment = await _unitOfWork.Shipments.GetShipmentWithFullDetailsAsync(trackingNumber);

            if (shipment == null)
            {
                ViewBag.ErrorMessage = "Sorry, this tracking number does not exist.";
                return View();
            }

            return View(shipment);
        }

        // ==========================================
        // 5. شاشة تعديل الشحنة / تعيين سائق ومستودع (GET)
        // ==========================================
        public async Task<IActionResult> Edit(int id)
        {
            var shipment = await _unitOfWork.Shipments.GetByIdAsync(id);
            if (shipment == null) return NotFound();

            // تجهيز السائقين المتاحين فقط لتسليمهم الشحنة
            var allUsers = await _unitOfWork.Shipments.FindAsync(s => true); // مجرد مثال، الأفضل جلبهم عبر UserManager
            var warehouses = await _unitOfWork.Warehouses.GetAllAsync();

            ViewBag.WarehouseId = new SelectList(warehouses, "Id", "Name", shipment.WarehouseId);
            // سنمرر حالات الشحنة الـ Enum لتغييرها يدوياً إن لزم الأمر
            ViewBag.Status = new SelectList(Enum.GetValues(typeof(ShipmentStatus)), shipment.Status);

            return View(shipment);
        }

        // ==========================================
        // 6. معالجة التعديل وبث التحديث اللحظي عبر SignalR (POST)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Shipment updatedShipment)
        {
            if (id != updatedShipment.Id) return NotFound();

            var dbShipment = await _unitOfWork.Shipments.GetByIdAsync(id);
            if (dbShipment == null) return NotFound();

            // الاحتفاظ بالحالة القديمة للمقارنة
            var oldStatus = dbShipment.Status;

            try
            {
                dbShipment.WarehouseId = updatedShipment.WarehouseId;
                dbShipment.Status = updatedShipment.Status;

                _unitOfWork.Shipments.Update(dbShipment);

                var trackingLog = new ShipmentLog
                {
                    ShipmentId = dbShipment.Id,
                    StatusUpdated = dbShipment.Status,
                    Notes = $"Shipment status manually updated to {dbShipment.Status}.",
                    Timestamp = DateTime.UtcNow
                };
                await _unitOfWork.ShipmentLogs.AddAsync(trackingLog);
                await _unitOfWork.CompleteAsync();

                // 🔥 خطوة الإشعارات الذكية: إذا تغيرت الحالة وكان البريد متوفراً
                if (oldStatus != dbShipment.Status && !string.IsNullOrEmpty(dbShipment.ReceiverEmail))
                {
                    // 🔥 التعديل: إزالة كلمة Enums والاعتماد على اسم الـ Enum المباشر والمرفوع في الـ Namespaces
                    if (dbShipment.Status == ShipmentStatus.InTransit || dbShipment.Status == ShipmentStatus.Delivered)
                    {
                        // بناء رابط التتبع المباشر للعميل
                        string trackingUrl = $"{Request.Scheme}://{Request.Host}/Shipment/Track?trackingNumber={dbShipment.TrackingNumber}";

                        string subject = $"LogiChain Shipment Update: {dbShipment.TrackingNumber} is now {dbShipment.Status}";

                        // تصميم قالب إيميل HTML أنيق ومبسط
                        string emailBody = $@"
                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: auto; border: 1px solid #eee; padding: 20px; border-radius: 10px;'>
                        <h2 style='color: #0d6efd; text-align: center;'>LogiChain Logistics Update</h2>
                        <p>Dear Customer,</p>
                        <p>Your shipment status has been updated. Here are the latest details:</p>
                        <table style='width: 100%; border-collapse: collapse;'>
                            <tr><td style='padding: 8px; font-weight: bold;'>Tracking Number:</td><td style='padding: 8px;'>{dbShipment.TrackingNumber}</td></tr>
                            <tr><td style='padding: 8px; font-weight: bold;'>Current Status:</td><td style='padding: 8px;'><span style='background-color: #0d6efd; color: white; padding: 4px 8px; border-radius: 5px;'>{dbShipment.Status}</span></td></tr>
                            <tr><td style='padding: 8px; font-weight: bold;'>Weight:</td><td style='padding: 8px;'>{dbShipment.Weight} KG</td></tr>
                        </table>
                        <br/>
                        <div style='text-align: center; margin-top: 20px;'>
                            <a href='{trackingUrl}' style='background-color: #198754; color: white; padding: 12px 25px; text-decoration: none; border-radius: 5px; font-weight: bold;'>Track Your Shipment Live</a>
                        </div>
                        <br/>
                        <p style='font-size: 12px; color: #777; text-align: center;'>Thank you for trusting LogiChain. This is an automated notification.</p>
                    </div>";

                        // إرسال الإيميل بـ Background Task لكي لا يعطل استجابة الصفحة للمستخدم
                        _ = Task.Run(() => _emailSender.SendEmailAsync(dbShipment.ReceiverEmail, subject, emailBody));
                    }
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Unable to save changes. Error: " + ex.Message);
            }

            var warehouses = await _unitOfWork.Warehouses.GetAllAsync();
            ViewBag.WarehouseId = new SelectList(warehouses, "Id", "Name", updatedShipment.WarehouseId);
            ViewBag.Status = new SelectList(Enum.GetValues(typeof(ShipmentStatus)), updatedShipment.Status);

            return View(updatedShipment);
        }
        // ==========================================
        // 7. إلغاء الشحنة بدلاً من الحذف (Soft Delete / Cancel)
        // ==========================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelShipment(int id)
        {
            var shipment = await _unitOfWork.Shipments.GetByIdAsync(id);
            if (shipment == null) return NotFound();

            // نقوم بتغيير الحالة فقط لحفظ البيانات تاريخياً
            shipment.Status = ShipmentStatus.Delayed; // أو إضافة Cancelled إلى الـ Enum
            _unitOfWork.Shipments.Update(shipment);

            var cancelLog = new ShipmentLog
            {
                ShipmentId = shipment.Id,
                StatusUpdated = shipment.Status,
                Notes = "Shipment was officially CANCELLED/HALTED by the administrator.",
                Timestamp = DateTime.UtcNow
            };
            await _unitOfWork.ShipmentLogs.AddAsync(cancelLog);
            await _unitOfWork.CompleteAsync();

            return RedirectToAction(nameof(Index));
        }

        // 8. عرض تفاصيل شحنة واحدة محددة
        public async Task<IActionResult> Details(int id)
        {
            // جلب الشحنة بالاعتماد على الـ TrackingNumber أو جلبها شاملة الـ Logs برقم الـ Id
            var shipment = await _unitOfWork.Shipments.GetByIdAsync(id);

            if (shipment == null) return NotFound();

            // جلب الـ Logs الخاصة بهذه الشحنة بشكل منفصل وتضمينها
            shipment.ShipmentLogs = (await _unitOfWork.ShipmentLogs.FindAsync(l => l.ShipmentId == id)).OrderByDescending(l => l.Timestamp).ToList();

            return View(shipment);
        }
    }
}