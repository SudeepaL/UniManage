using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniManage.Data;
using UniManage.Models;

namespace UniManage.Controllers
{
    [Authorize]
    public class MessageController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<User> _userManager;

        public MessageController(ApplicationDbContext context, UserManager<User> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Message/Inbox
        public async Task<IActionResult> Inbox()
        {
            var user = await _userManager.GetUserAsync(User);

            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Where(m => m.ReceiverId == user.Id)
                .OrderByDescending(m => m.SentDate)
                .ToListAsync();

            var unreadCount = messages.Count(m => !m.IsRead);
            ViewBag.UnreadCount = unreadCount;

            return View(messages);
        }

        // GET: Message/Sent
        public async Task<IActionResult> Sent()
        {
            var user = await _userManager.GetUserAsync(User);

            var messages = await _context.Messages
                .Include(m => m.Receiver)
                .Where(m => m.SenderId == user.Id)
                .OrderByDescending(m => m.SentDate)
                .ToListAsync();

            return View(messages);
        }

        // GET: Message/Compose
        public async Task<IActionResult> Compose(string receiverId = null)
        {
            var user = await _userManager.GetUserAsync(User);

            // Get list of potential recipients based on user role
            List<User> recipients = new List<User>();

            if (User.IsInRole("Student"))
            {
                // Students can message their lecturers
                var student = await _context.Students
                    .FirstOrDefaultAsync(s => s.UserId == user.Id);

                if (student != null)
                {
                    var lecturerIds = await _context.Enrollments
                        .Where(e => e.StudentId == student.StudentId)
                        .Select(e => e.Course.Lecturer.UserId)
                        .Distinct()
                        .ToListAsync();

                    recipients = await _userManager.Users
                        .Where(u => lecturerIds.Contains(u.Id))
                        .ToListAsync();
                }
            }
            else if (User.IsInRole("Lecturer"))
            {
                // Lecturers can message their students
                var lecturer = await _context.Lecturers
                    .FirstOrDefaultAsync(l => l.UserId == user.Id);

                if (lecturer != null)
                {
                    var studentIds = await _context.Courses
                        .Where(c => c.LecturerId == lecturer.LecturerId)
                        .SelectMany(c => c.Enrollments)
                        .Select(e => e.Student.UserId)
                        .Distinct()
                        .ToListAsync();

                    recipients = await _userManager.Users
                        .Where(u => studentIds.Contains(u.Id))
                        .ToListAsync();
                }
            }
            else if (User.IsInRole("Admin"))
            {
                // Admins can message everyone
                recipients = await _userManager.Users
                    .Where(u => u.Id != user.Id)
                    .ToListAsync();
            }

            ViewBag.Recipients = recipients;
            ViewBag.SelectedReceiverId = receiverId;

            return View();
        }

        // POST: Message/Compose
        [HttpPost]
        public async Task<IActionResult> Compose(string receiverId, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(receiverId) || string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(body))
            {
                ModelState.AddModelError("", "All fields are required.");
                return View();
            }

            var user = await _userManager.GetUserAsync(User);

            var message = new Message
            {
                SenderId = user.Id,
                ReceiverId = receiverId,
                Subject = subject,
                Body = body,
                SentDate = DateTime.Now,
                IsRead = false
            };

            _context.Messages.Add(message);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Message sent successfully!";
            return RedirectToAction("Sent");
        }

        // GET: Message/View/5
        public async Task<IActionResult> View(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            var message = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .FirstOrDefaultAsync(m => m.MessageId == id);

            if (message == null)
            {
                return NotFound();
            }

            // Check if user is sender or receiver
            if (message.SenderId != user.Id && message.ReceiverId != user.Id)
            {
                return Forbid();
            }

            // Mark as read if user is receiver
            if (message.ReceiverId == user.Id && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            return View(message);
        }

        // POST: Message/Delete/5
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _userManager.GetUserAsync(User);

            var message = await _context.Messages
                .FirstOrDefaultAsync(m => m.MessageId == id);

            if (message == null)
            {
                return NotFound();
            }

            // Only sender or receiver can delete
            if (message.SenderId != user.Id && message.ReceiverId != user.Id)
            {
                return Forbid();
            }

            _context.Messages.Remove(message);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Message deleted successfully!";
            return RedirectToAction("Inbox");
        }

        // GET: Message/Reply/5
        public async Task<IActionResult> Reply(int id)
        {
            var message = await _context.Messages
                .Include(m => m.Sender)
                .FirstOrDefaultAsync(m => m.MessageId == id);

            if (message == null)
            {
                return NotFound();
            }

            var user = await _userManager.GetUserAsync(User);

            // Prepare reply
            ViewBag.OriginalMessage = message;
            ViewBag.ReceiverId = message.SenderId;
            ViewBag.Subject = "RE: " + message.Subject;

            return View();
        }

        // POST: Message/Reply/5
        [HttpPost]
        public async Task<IActionResult> Reply(int id, string receiverId, string subject, string body)
        {
            var user = await _userManager.GetUserAsync(User);

            var replyMessage = new Message
            {
                SenderId = user.Id,
                ReceiverId = receiverId,
                Subject = subject,
                Body = body,
                SentDate = DateTime.Now,
                IsRead = false
            };

            _context.Messages.Add(replyMessage);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Reply sent successfully!";
            return RedirectToAction("Sent");
        }

        // GET: Partial view for unread count (for navbar badge)
        public async Task<int> GetUnreadCount()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return 0;

            return await _context.Messages
                .Where(m => m.ReceiverId == user.Id && !m.IsRead)
                .CountAsync();
        }
    }
}