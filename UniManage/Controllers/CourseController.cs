using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;
using UniManage.ViewModels;

namespace UniManage.Controllers
{
    public class CourseController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public CourseController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ========== ADMIN ACTIONS ==========

        // GET: Course/Manage (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage()
        {
            var courses = await _context.Courses
                .Include(c => c.Lecturer)
                .ThenInclude(l => l.User)
                .ToListAsync();

            return View(courses);
        }

        // GET: Course/Create (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            // Get all lecturers to populate dropdown
            var lecturers = await _context.Lecturers
                .Include(l => l.User)
                .ToListAsync();

            ViewBag.Lecturers = lecturers;
            return View();
        }

        // POST: Course/Create (Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(CreateCourseViewModel model)
        {
            if (ModelState.IsValid)
            {
                var course = new Course
                {
                    CourseCode = model.CourseCode,
                    CourseName = model.CourseName,
                    Description = model.Description,
                    Credits = model.Credits,
                    MaxStudents = model.MaxStudents,
                    LecturerId = model.LecturerId
                };

                _context.Courses.Add(course);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Course created successfully!";
                return RedirectToAction("Manage");
            }

            var lecturers = await _context.Lecturers
                .Include(l => l.User)
                .ToListAsync();

            ViewBag.Lecturers = lecturers;
            return View(model);
        }

        // GET: Course/Edit/5 (Admin only)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course == null)
            {
                return NotFound();
            }

            var lecturers = await _context.Lecturers
                .Include(l => l.User)
                .ToListAsync();

            ViewBag.Lecturers = lecturers;

            var model = new CreateCourseViewModel
            {
                CourseCode = course.CourseCode,
                CourseName = course.CourseName,
                Description = course.Description,
                Credits = course.Credits,
                MaxStudents = course.MaxStudents,
                LecturerId = course.LecturerId
            };

            ViewBag.CourseId = id;
            return View(model);
        }

        // POST: Course/Edit/5 (Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id, CreateCourseViewModel model)
        {
            if (ModelState.IsValid)
            {
                var course = await _context.Courses.FindAsync(id);
                if (course == null)
                {
                    return NotFound();
                }

                course.CourseCode = model.CourseCode;
                course.CourseName = model.CourseName;
                course.Description = model.Description;
                course.Credits = model.Credits;
                course.MaxStudents = model.MaxStudents;
                course.LecturerId = model.LecturerId;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Course updated successfully!";
                return RedirectToAction("Manage");
            }

            var lecturers = await _context.Lecturers
                .Include(l => l.User)
                .ToListAsync();

            ViewBag.Lecturers = lecturers;
            ViewBag.CourseId = id;
            return View(model);
        }

        // POST: Course/Delete/5 (Admin only)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course == null)
            {
                return NotFound();
            }

            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Course deleted successfully!";
            return RedirectToAction("Manage");
        }

        // ========== STUDENT ACTIONS ==========

        // GET: Course/Browse (Student only)
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Browse()
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                return RedirectToAction("CompleteProfile", "Student");
            }

            // Get enrolled course IDs
            var enrolledCourseIds = await _context.Enrollments
                .Where(e => e.StudentId == student.StudentId)
                .Select(e => e.CourseId)
                .ToListAsync();

            // Get all courses with enrollment count
            var courses = await _context.Courses
                .Include(c => c.Lecturer)
                .ThenInclude(l => l.User)
                .Include(c => c.Enrollments)
                .Select(c => new
                {
                    Course = c,
                    EnrolledCount = c.Enrollments.Count,
                    IsEnrolled = enrolledCourseIds.Contains(c.CourseId)
                })
                .ToListAsync();

            ViewBag.Courses = courses;
            return View();
        }

        // POST: Course/Enroll/5 (Student only)
        [HttpPost]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Enroll(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                TempData["Error"] = "Please complete your profile first.";
                return RedirectToAction("Browse");
            }

            var course = await _context.Courses
                .Include(c => c.Enrollments)
                .FirstOrDefaultAsync(c => c.CourseId == id);

            if (course == null)
            {
                TempData["Error"] = "Course not found.";
                return RedirectToAction("Browse");
            }

            // Check if already enrolled
            var existingEnrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.StudentId == student.StudentId && e.CourseId == id);

            if (existingEnrollment != null)
            {
                TempData["Error"] = "You are already enrolled in this course.";
                return RedirectToAction("Browse");
            }

            // Check capacity
            if (course.Enrollments.Count >= course.MaxStudents)
            {
                TempData["Error"] = "This course is full.";
                return RedirectToAction("Browse");
            }

            // Create enrollment
            var enrollment = new Enrollment
            {
                StudentId = student.StudentId,
                CourseId = id,
                EnrollmentDate = DateTime.Now,
                Status = "Active"
            };

            _context.Enrollments.Add(enrollment);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Successfully enrolled in {course.CourseName}!";
            return RedirectToAction("Browse");
        }

        // ========== LECTURER ACTIONS ==========

        // GET: Course/MyCourses (Lecturer only)
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> MyCourses()
        {
            var user = await _userManager.GetUserAsync(User);
            var lecturer = await _context.Lecturers
                .FirstOrDefaultAsync(l => l.UserId == user.Id);

            if (lecturer == null)
            {
                return RedirectToAction("CompleteProfile", "Lecturer");
            }

            var courses = await _context.Courses
                .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
                .ThenInclude(s => s.User)
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .ToListAsync();

            return View(courses);
        }

        // GET: Course/Details/5 (All authenticated users)
        [Authorize]
        public async Task<IActionResult> Details(int id)
        {
            var course = await _context.Courses
                .Include(c => c.Lecturer)
                .ThenInclude(l => l.User)
                .Include(c => c.Enrollments)
                .ThenInclude(e => e.Student)
                .ThenInclude(s => s.User)
                .FirstOrDefaultAsync(c => c.CourseId == id);

            if (course == null)
            {
                return NotFound();
            }

            return View(course);
        }
    }
}