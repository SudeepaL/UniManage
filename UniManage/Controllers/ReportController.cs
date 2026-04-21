using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public ReportController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ========== ADMIN REPORTS ==========

        // GET: Report/AdminDashboard
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AdminDashboard()
        {
            // Total counts
            var totalStudents = await _context.Students.CountAsync();
            var totalLecturers = await _context.Lecturers.CountAsync();
            var totalCourses = await _context.Courses.CountAsync();
            var totalEnrollments = await _context.Enrollments.CountAsync();
            var totalAssignments = await _context.Assignments.CountAsync();

            // Active enrollments
            var activeEnrollments = await _context.Enrollments
                .Where(e => e.Status == "Active")
                .CountAsync();

            // Course popularity (top 5)
            var popularCourses = await _context.Courses
                .Include(c => c.Enrollments)
                .OrderByDescending(c => c.Enrollments.Count)
                .Take(5)
                .Select(c => new
                {
                    CourseName = c.CourseName,
                    EnrollmentCount = c.Enrollments.Count
                })
                .ToListAsync();

            // Department distribution
            var departmentStats = await _context.Students
                .GroupBy(s => s.Department)
                .Select(g => new
                {
                    Department = g.Key,
                    Count = g.Count()
                })
                .ToListAsync();

            // Recent enrollments
            var recentEnrollments = await _context.Enrollments
                .Include(e => e.Student)
                .ThenInclude(s => s.User)
                .Include(e => e.Course)
                .OrderByDescending(e => e.EnrollmentDate)
                .Take(10)
                .ToListAsync();

            ViewBag.TotalStudents = totalStudents;
            ViewBag.TotalLecturers = totalLecturers;
            ViewBag.TotalCourses = totalCourses;
            ViewBag.TotalEnrollments = totalEnrollments;
            ViewBag.TotalAssignments = totalAssignments;
            ViewBag.ActiveEnrollments = activeEnrollments;
            ViewBag.PopularCourses = popularCourses;
            ViewBag.DepartmentStats = departmentStats;
            ViewBag.RecentEnrollments = recentEnrollments;

            return View();
        }

        // GET: Report/CoursePopularity
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CoursePopularity()
        {
            var courses = await _context.Courses
                .Include(c => c.Enrollments)
                .Include(c => c.Lecturer)
                .ThenInclude(l => l.User)
                .OrderByDescending(c => c.Enrollments.Count)
                .ToListAsync();

            return View(courses);
        }

        // GET: Report/StudentPerformance
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> StudentPerformance()
        {
            var students = await _context.Students
                .Include(s => s.User)
                .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
                .Include(s => s.Submissions)
                .ToListAsync();

            var studentStats = students.Select(s => new
            {
                Student = s,
                TotalEnrollments = s.Enrollments.Count,
                CompletedCourses = s.Enrollments.Count(e => e.Status == "Completed"),
                TotalSubmissions = s.Submissions.Count,
                GradedSubmissions = s.Submissions.Count(sub => sub.MarksObtained.HasValue),
                AverageGrade = s.Submissions.Any(sub => sub.MarksObtained.HasValue)
                    ? s.Submissions.Where(sub => sub.MarksObtained.HasValue)
                        .Average(sub => sub.MarksObtained.Value)
                    : 0
            }).ToList();

            ViewBag.StudentStats = studentStats;
            return View();
        }

        // ========== LECTURER REPORTS ==========

        // GET: Report/LecturerDashboard
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> LecturerDashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            var lecturer = await _context.Lecturers
                .FirstOrDefaultAsync(l => l.UserId == user.Id);

            if (lecturer == null)
            {
                return RedirectToAction("CompleteProfile", "Lecturer");
            }

            // Get lecturer's courses
            var courses = await _context.Courses
                .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
                .Include(c => c.Assignments)
                .ThenInclude(a => a.Submissions)
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .ToListAsync();

            var totalStudents = courses.Sum(c => c.Enrollments.Count);
            var totalAssignments = courses.Sum(c => c.Assignments.Count);
            var totalSubmissions = courses.SelectMany(c => c.Assignments).Sum(a => a.Submissions.Count);
            var pendingGrading = courses.SelectMany(c => c.Assignments)
                .SelectMany(a => a.Submissions)
                .Count(s => s.Status != "Graded");

            // Course performance
            var courseStats = courses.Select(c => new
            {
                Course = c,
                EnrolledStudents = c.Enrollments.Count,
                TotalAssignments = c.Assignments.Count,
                SubmissionRate = c.Assignments.Any()
                    ? (double)c.Assignments.Sum(a => a.Submissions.Count) / (c.Enrollments.Count * c.Assignments.Count) * 100
                    : 0
            }).ToList();

            ViewBag.TotalCourses = courses.Count;
            ViewBag.TotalStudents = totalStudents;
            ViewBag.TotalAssignments = totalAssignments;
            ViewBag.TotalSubmissions = totalSubmissions;
            ViewBag.PendingGrading = pendingGrading;
            ViewBag.CourseStats = courseStats;

            return View();
        }

        // GET: Report/CoursePerformance/5
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> CoursePerformance(int id)
        {
            var course = await _context.Courses
                .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
                .ThenInclude(s => s.User)
                .Include(c => c.Assignments)
                .ThenInclude(a => a.Submissions)
                .FirstOrDefaultAsync(c => c.CourseId == id);

            if (course == null)
            {
                return NotFound();
            }

            // Student performance in this course
            var studentPerformance = course.Enrollments.Select(e => new
            {
                Student = e.Student,
                Enrollment = e,
                SubmittedAssignments = course.Assignments
                    .Count(a => a.Submissions.Any(s => s.StudentId == e.StudentId)),
                TotalAssignments = course.Assignments.Count,
                AverageGrade = course.Assignments
                    .SelectMany(a => a.Submissions)
                    .Where(s => s.StudentId == e.StudentId && s.MarksObtained.HasValue)
                    .Any()
                    ? course.Assignments
                        .SelectMany(a => a.Submissions)
                        .Where(s => s.StudentId == e.StudentId && s.MarksObtained.HasValue)
                        .Average(s => (double)s.MarksObtained.Value)
                    : 0
            }).ToList();

            ViewBag.Course = course;
            ViewBag.StudentPerformance = studentPerformance;

            return View();
        }

        // ========== STUDENT REPORTS ==========

        // GET: Report/MyPerformance
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> MyPerformance()
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
                .Include(s => s.Enrollments)
                .ThenInclude(e => e.Course)
                .Include(s => s.Submissions)
                .ThenInclude(sub => sub.Assignment)
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                return RedirectToAction("CompleteProfile", "Student");
            }

            // Overall stats
            var totalEnrollments = student.Enrollments.Count;
            var activeEnrollments = student.Enrollments.Count(e => e.Status == "Active");
            var completedCourses = student.Enrollments.Count(e => e.Status == "Completed");
            var totalSubmissions = student.Submissions.Count;
            var gradedSubmissions = student.Submissions.Count(s => s.MarksObtained.HasValue);

            // Average grade
            var averageGrade = gradedSubmissions > 0
                ? student.Submissions
                    .Where(s => s.MarksObtained.HasValue)
                    .Average(s => s.MarksObtained.Value)
                : 0;

            // Course-wise performance
            var coursePerformance = student.Enrollments.Select(e => new
            {
                Course = e.Course,
                Enrollment = e,
                AssignmentsSubmitted = student.Submissions.Count(s => s.Assignment.CourseId == e.CourseId),
                TotalAssignments = _context.Assignments.Count(a => a.CourseId == e.CourseId),
                AverageGrade = student.Submissions
                    .Where(s => s.Assignment.CourseId == e.CourseId && s.MarksObtained.HasValue)
                    .Any()
                    ? student.Submissions
                        .Where(s => s.Assignment.CourseId == e.CourseId && s.MarksObtained.HasValue)
                        .Average(s => (double)s.MarksObtained.Value)
                    : 0
            }).ToList();

            ViewBag.Student = student;
            ViewBag.TotalEnrollments = totalEnrollments;
            ViewBag.ActiveEnrollments = activeEnrollments;
            ViewBag.CompletedCourses = completedCourses;
            ViewBag.TotalSubmissions = totalSubmissions;
            ViewBag.GradedSubmissions = gradedSubmissions;
            ViewBag.AverageGrade = averageGrade;
            ViewBag.CoursePerformance = coursePerformance;

            return View();
        }
    }
}