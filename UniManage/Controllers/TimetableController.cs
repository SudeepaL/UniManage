using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize]
    public class TimetableController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public TimetableController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Timetable/Index - shows timetable for current user
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);
            List<TimetableEntry> entries = new();

            if (User.IsInRole("Student"))
            {
                var student = await _context.Students.FirstOrDefaultAsync(s => s.UserId == user.Id);
                if (student != null)
                {
                    var enrolledCourseIds = await _context.Enrollments
                        .Where(e => e.StudentId == student.StudentId && e.Status == "Active")
                        .Select(e => e.CourseId)
                        .ToListAsync();

                    entries = await _context.TimetableEntries
                        .Include(t => t.Course).ThenInclude(c => c.Lecturer).ThenInclude(l => l.User)
                        .Where(t => enrolledCourseIds.Contains(t.CourseId))
                        .ToListAsync();
                }
            }
            else if (User.IsInRole("Lecturer"))
            {
                var lecturer = await _context.Lecturers.FirstOrDefaultAsync(l => l.UserId == user.Id);
                if (lecturer != null)
                {
                    entries = await _context.TimetableEntries
                        .Include(t => t.Course)
                        .Where(t => t.Course.LecturerId == lecturer.LecturerId)
                        .ToListAsync();
                }
            }
            else if (User.IsInRole("Admin"))
            {
                entries = await _context.TimetableEntries
                    .Include(t => t.Course).ThenInclude(c => c.Lecturer).ThenInclude(l => l.User)
                    .ToListAsync();
            }

            // Group by day
            var days = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
            ViewBag.Days = days;
            ViewBag.EntriesByDay = days.ToDictionary(
                day => day,
                day => entries.Where(e => e.DayOfWeek == day).OrderBy(e => e.StartTime).ToList()
            );

            return View(entries);
        }

        // GET: Timetable/Manage (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            var entries = await _context.TimetableEntries
                .Include(t => t.Course).ThenInclude(c => c.Lecturer).ThenInclude(l => l.User)
                .OrderBy(t => t.DayOfWeek).ThenBy(t => t.StartTime)
                .ToListAsync();

            return View(entries);
        }

        // GET: Timetable/Create (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.Courses = await _context.Courses.Include(c => c.Lecturer).ThenInclude(l => l.User).ToListAsync();
            ViewBag.Days = new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
            return View();
        }

        // POST: Timetable/Create
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(int courseId, string dayOfWeek, string startTime, string endTime, string room, string notes)
        {
            var entry = new TimetableEntry
            {
                CourseId = courseId,
                DayOfWeek = dayOfWeek,
                StartTime = TimeSpan.Parse(startTime),
                EndTime = TimeSpan.Parse(endTime),
                Room = room,
                Notes = notes
            };

            _context.TimetableEntries.Add(entry);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Timetable entry added!";
            return RedirectToAction("Manage");
        }

        // POST: Timetable/Delete/5
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var entry = await _context.TimetableEntries.FindAsync(id);
            if (entry != null)
            {
                _context.TimetableEntries.Remove(entry);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Timetable entry deleted.";
            }
            return RedirectToAction("Manage");
        }
    }
}