using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public StudentDashboardController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            var student = await _context.Students
                .Include(s => s.Enrollments).ThenInclude(e => e.Course).ThenInclude(c => c.Assignments)
                .Include(s => s.Submissions)
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
                return RedirectToAction("CompleteProfile", "Student");

            ViewBag.UserName = user.Email;
            ViewBag.StudentName = $"{user.FirstName} {user.LastName}";

            // Stats
            ViewBag.TotalEnrollments = student.Enrollments.Count(e => e.Status == "Active");

            var allAssignments = student.Enrollments
                .Where(e => e.Status == "Active")
                .SelectMany(e => e.Course.Assignments)
                .ToList();

            var submittedIds = student.Submissions.Select(s => s.AssignmentId).ToHashSet();

            ViewBag.SubmittedAssignments = student.Submissions.Count;
            ViewBag.PendingAssignments = allAssignments.Count(a => !submittedIds.Contains(a.AssignmentId) && a.DueDate > DateTime.Now);

            var gradedSubmissions = student.Submissions.Where(s => s.MarksObtained.HasValue).ToList();
            ViewBag.AverageGrade = gradedSubmissions.Any()
                ? gradedSubmissions.Average(s => s.MarksObtained.Value)
                : (double?)null;

            // Upcoming assignments (not submitted, ordered by due date)
            ViewBag.UpcomingAssignments = allAssignments
                .Where(a => !submittedIds.Contains(a.AssignmentId))
                .OrderBy(a => a.DueDate)
                .Take(5)
                .Select(a => new
                {
                    a.Title,
                    CourseName = a.Course?.CourseName ?? "",
                    a.DueDate,
                    IsOverdue = a.DueDate < DateTime.Now
                })
                .Cast<dynamic>()
                .ToList();

            return View();
        }
    }
}