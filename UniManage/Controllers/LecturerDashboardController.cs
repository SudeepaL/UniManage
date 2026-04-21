using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize(Roles = "Lecturer")]
    public class LecturerDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public LecturerDashboardController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            var lecturer = await _context.Lecturers
                .FirstOrDefaultAsync(l => l.UserId == user.Id);

            if (lecturer == null)
                return RedirectToAction("CompleteProfile", "Lecturer");

            // Get courses with related data
            var courses = await _context.Courses
                .Include(c => c.Enrollments)
                .Include(c => c.Assignments).ThenInclude(a => a.Submissions)
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .ToListAsync();

            // Stats
            ViewBag.TotalCourses = courses.Count;
            ViewBag.TotalStudents = courses.Sum(c => c.Enrollments.Count);
            ViewBag.TotalAssignments = courses.Sum(c => c.Assignments.Count);
            ViewBag.PendingGrading = courses
                .SelectMany(c => c.Assignments)
                .SelectMany(a => a.Submissions)
                .Count(s => s.Status != "Graded");

            // Recent submissions
            ViewBag.RecentSubmissions = courses
                .SelectMany(c => c.Assignments)
                .SelectMany(a => a.Submissions)
                .OrderByDescending(s => s.SubmissionDate)
                .Take(5)
                .ToList();

            ViewBag.Courses = courses;
            ViewBag.LecturerName = $"{user.FirstName} {user.LastName}";

            return View();
        }
    }
}