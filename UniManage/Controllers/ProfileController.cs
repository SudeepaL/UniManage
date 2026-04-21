using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly UserManager<User> _userManager;
        private readonly IWebHostEnvironment _environment;

        public ProfileController(UserManager<User> userManager, IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _environment = environment;
        }

        // GET: Profile/Index
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            return View(user);
        }

        // POST: Profile/UploadPhoto
        [HttpPost]
        public async Task<IActionResult> UploadPhoto(IFormFile photo)
        {
            var user = await _userManager.GetUserAsync(User);

            if (photo != null && photo.Length > 0)
            {
                // Validate file type
                var allowedTypes = new[] { "image/jpeg", "image/png", "image/gif", "image/webp" };
                if (!allowedTypes.Contains(photo.ContentType.ToLower()))
                {
                    TempData["Error"] = "Only image files (JPG, PNG, GIF, WEBP) are allowed.";
                    return RedirectToAction("Index");
                }

                // Validate file size (max 2MB)
                if (photo.Length > 2 * 1024 * 1024)
                {
                    TempData["Error"] = "File size must be under 2MB.";
                    return RedirectToAction("Index");
                }

                // Save file
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "profiles");
                Directory.CreateDirectory(uploadsFolder);

                var ext = Path.GetExtension(photo.FileName);
                var fileName = $"profile_{user.Id}{ext}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await photo.CopyToAsync(stream);
                }

                // Save path to user
                user.ProfilePhoto = "/uploads/profiles/" + fileName;
                await _userManager.UpdateAsync(user);

                TempData["Success"] = "Profile photo updated successfully!";
            }

            return RedirectToAction("Index");
        }

        // POST: Profile/UpdateInfo
        [HttpPost]
        public async Task<IActionResult> UpdateInfo(string firstName, string lastName)
        {
            var user = await _userManager.GetUserAsync(User);
            user.FirstName = firstName;
            user.LastName = lastName;
            await _userManager.UpdateAsync(user);

            TempData["Success"] = "Profile updated successfully!";
            return RedirectToAction("Index");
        }

        // POST: Profile/ChangePassword
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "New passwords do not match.";
                return RedirectToAction("Index");
            }

            var user = await _userManager.GetUserAsync(User);
            var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);

            if (result.Succeeded)
            {
                TempData["Success"] = "Password changed successfully!";
            }
            else
            {
                TempData["Error"] = string.Join(", ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction("Index");
        }
    }
}