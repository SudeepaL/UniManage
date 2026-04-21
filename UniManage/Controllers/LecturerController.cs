using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    public class LecturerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public LecturerController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Lecturer/Manage (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            var lecturers = await _context.Lecturers
                .Include(l => l.User)
                .Include(l => l.Courses)
                .ToListAsync();

            return View(lecturers);
        }

        // GET: Lecturer/Create (Admin only)
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Lecturer/Create (Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(string firstName, string lastName, string email,
            string password, string employeeNumber, string department, string specialization)
        {
            if (ModelState.IsValid)
            {
                // Create User account
                var user = new User
                {
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email,
                    UserName = email,
                    CreatedAt = DateTime.Now
                };

                var result = await _userManager.CreateAsync(user, password);

                if (result.Succeeded)
                {
                    // Assign Lecturer role
                    await _userManager.AddToRoleAsync(user, "Lecturer");

                    // Create Lecturer profile
                    var lecturer = new Lecturer
                    {
                        UserId = user.Id,
                        EmployeeNumber = employeeNumber,
                        Department = department,
                        Specialization = specialization
                    };

                    _context.Lecturers.Add(lecturer);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Lecturer created successfully!";
                    return RedirectToAction("Manage");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }

            return View();
        }

        // GET: Lecturer/Delete/5 (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var lecturer = await _context.Lecturers
                .Include(l => l.User)
                .FirstOrDefaultAsync(l => l.LecturerId == id);

            if (lecturer == null)
            {
                return NotFound();
            }

            return View(lecturer);
        }

        // POST: Lecturer/Delete/5 (Admin only)
        [HttpPost, ActionName("Delete")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lecturer = await _context.Lecturers
                .Include(l => l.User)
                .FirstOrDefaultAsync(l => l.LecturerId == id);

            if (lecturer == null)
            {
                return NotFound();
            }

            var user = lecturer.User;

            _context.Lecturers.Remove(lecturer);
            await _context.SaveChangesAsync();

            await _userManager.DeleteAsync(user);

            TempData["Success"] = "Lecturer deleted successfully!";
            return RedirectToAction("Manage");
        }

        // GET: Lecturer/CompleteProfile (For new lecturers who login first time)
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> CompleteProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            var lecturer = await _context.Lecturers
                .FirstOrDefaultAsync(l => l.UserId == user.Id);

            if (lecturer != null)
            {
                return RedirectToAction("Index", "LecturerDashboard");
            }

            return View();
        }

        // POST: Lecturer/CompleteProfile
        [HttpPost]
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> CompleteProfile(string employeeNumber, string department, string specialization)
        {
            var user = await _userManager.GetUserAsync(User);

            var lecturer = new Lecturer
            {
                UserId = user.Id,
                EmployeeNumber = employeeNumber,
                Department = department,
                Specialization = specialization
            };

            _context.Lecturers.Add(lecturer);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Profile completed successfully!";
            return RedirectToAction("Index", "LecturerDashboard");
        }
    }
}