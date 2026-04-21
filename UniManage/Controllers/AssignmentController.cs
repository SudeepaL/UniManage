using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    public class AssignmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;
        private readonly IWebHostEnvironment _environment;

        public AssignmentController(ApplicationDbContext context, UserManager<User> userManager, IWebHostEnvironment environment)
        {
            _context = context;
            _userManager = userManager;
            _environment = environment;
        }

        // ========== LECTURER ACTIONS ==========

        // GET: Assignment/Manage (Lecturer only)
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Manage()
        {
            var user = await _userManager.GetUserAsync(User);
            var lecturer = await _context.Lecturers
                .FirstOrDefaultAsync(l => l.UserId == user.Id);

            if (lecturer == null)
            {
                return RedirectToAction("CompleteProfile", "Lecturer");
            }

            var assignments = await _context.Assignments
                .Include(a => a.Course)
                .Include(a => a.Submissions)
                .Where(a => a.Course.LecturerId == lecturer.LecturerId)
                .OrderByDescending(a => a.DueDate)
                .ToListAsync();

            return View(assignments);
        }

        // GET: Assignment/Create
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Create()
        {
            var user = await _userManager.GetUserAsync(User);
            var lecturer = await _context.Lecturers
                .FirstOrDefaultAsync(l => l.UserId == user.Id);

            if (lecturer == null)
            {
                return RedirectToAction("CompleteProfile", "Lecturer");
            }

            var courses = await _context.Courses
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .ToListAsync();

            ViewBag.Courses = courses;
            return View();
        }

        // POST: Assignment/Create
        [HttpPost]
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Create(string title, string description, DateTime dueDate, int maxMarks, int courseId)
        {
            if (ModelState.IsValid)
            {
                var assignment = new Assignment
                {
                    Title = title,
                    Description = description,
                    DueDate = dueDate,
                    MaxMarks = maxMarks,
                    CourseId = courseId
                };

                _context.Assignments.Add(assignment);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Assignment created successfully!";
                return RedirectToAction("Manage");
            }

            var user = await _userManager.GetUserAsync(User);
            var lecturer = await _context.Lecturers
                .FirstOrDefaultAsync(l => l.UserId == user.Id);

            var courses = await _context.Courses
                .Where(c => c.LecturerId == lecturer.LecturerId)
                .ToListAsync();

            ViewBag.Courses = courses;
            return View();
        }

        // GET: Assignment/Submissions/5
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Submissions(int id)
        {
            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .Include(a => a.Submissions)
                .ThenInclude(s => s.Student)
                .ThenInclude(st => st.User)
                .FirstOrDefaultAsync(a => a.AssignmentId == id);

            if (assignment == null)
            {
                return NotFound();
            }

            return View(assignment);
        }

        // POST: Assignment/Grade
        [HttpPost]
        [Authorize(Roles = "Lecturer")]
        public async Task<IActionResult> Grade(int submissionId, int marksObtained, string feedback)
        {
            var submission = await _context.AssignmentSubmissions.FindAsync(submissionId);

            if (submission == null)
            {
                return NotFound();
            }

            submission.MarksObtained = marksObtained;
            submission.Feedback = feedback;
            submission.Status = "Graded";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Assignment graded successfully!";
            return RedirectToAction("Submissions", new { id = submission.AssignmentId });
        }

        // ========== STUDENT ACTIONS ==========

        // GET: Assignment/MyAssignments (Student only)
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> MyAssignments()
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                return RedirectToAction("CompleteProfile", "Student");
            }

            // Get all assignments from enrolled courses
            var assignments = await _context.Enrollments
                .Where(e => e.StudentId == student.StudentId && e.Status == "Active")
                .SelectMany(e => e.Course.Assignments)
                .Include(a => a.Course)
                .Include(a => a.Submissions.Where(s => s.StudentId == student.StudentId))
                .OrderBy(a => a.DueDate)
                .ToListAsync();

            ViewBag.StudentId = student.StudentId;
            return View(assignments);
        }

        // GET: Assignment/Submit/5
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                return RedirectToAction("CompleteProfile", "Student");
            }

            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .FirstOrDefaultAsync(a => a.AssignmentId == id);

            if (assignment == null)
            {
                return NotFound();
            }

            // Check if already submitted
            var existingSubmission = await _context.AssignmentSubmissions
                .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == student.StudentId);

            if (existingSubmission != null)
            {
                TempData["Error"] = "You have already submitted this assignment.";
                return RedirectToAction("MyAssignments");
            }

            ViewBag.Assignment = assignment;
            ViewBag.StudentId = student.StudentId;
            return View();
        }

        // POST: Assignment/Submit/5
        [HttpPost]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Submit(int id, IFormFile file)
        {
            var user = await _userManager.GetUserAsync(User);
            var student = await _context.Students
                .FirstOrDefaultAsync(s => s.UserId == user.Id);

            if (student == null)
            {
                return RedirectToAction("CompleteProfile", "Student");
            }

            var assignment = await _context.Assignments.FindAsync(id);

            if (assignment == null)
            {
                return NotFound();
            }

            // Check if already submitted
            var existingSubmission = await _context.AssignmentSubmissions
                .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == student.StudentId);

            if (existingSubmission != null)
            {
                TempData["Error"] = "You have already submitted this assignment.";
                return RedirectToAction("MyAssignments");
            }

            string filePath = null;

            // Handle file upload
            if (file != null && file.Length > 0)
            {
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "assignments");
                Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
                filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                filePath = "/uploads/assignments/" + uniqueFileName;
            }

            // Create submission
            var submission = new AssignmentSubmission
            {
                AssignmentId = id,
                StudentId = student.StudentId,
                SubmissionDate = DateTime.Now,
                FilePath = filePath,
                Status = DateTime.Now > assignment.DueDate ? "Late" : "Submitted"
            };

            _context.AssignmentSubmissions.Add(submission);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Assignment submitted successfully!";
            return RedirectToAction("MyAssignments");
        }

        // GET: Assignment/Details/5 (Both Student and Lecturer)
        [Authorize]
        public async Task<IActionResult> Details(int id)
        {
            var assignment = await _context.Assignments
                .Include(a => a.Course)
                .ThenInclude(c => c.Lecturer)
                .ThenInclude(l => l.User)
                .FirstOrDefaultAsync(a => a.AssignmentId == id);

            if (assignment == null)
            {
                return NotFound();
            }

            return View(assignment);
        }
    }
}