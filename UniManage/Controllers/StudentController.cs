using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public StudentController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Student/CompleteProfile
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> CompleteProfile()
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student != null)
            {
                return RedirectToAction("Index", "StudentDashboard");
            }

            return View();
        }

        // POST: Student/CompleteProfile
        [HttpPost]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> CompleteProfile(string studentNumber, string department, int year)
        {
            var user = await _userManager.GetUserAsync(User);

            var student = new Student
            {
                UserId = user.Id,
                StudentNumber = studentNumber,
                Department = department,
                Year = year
            };

            _context.Students.Add(student);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Profile completed successfully!";
            return RedirectToAction("Index", "StudentDashboard");
        }

        // GET: Student/MyEnrollments
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> MyEnrollments()
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                return RedirectToAction("CompleteProfile");
            }

            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                .ThenInclude(c => c.Lecturer)
                .ThenInclude(l => l.User)
                .Where(e => e.StudentId == student.StudentId)
                .ToListAsync();

            return View(enrollments);
        }
    }
}