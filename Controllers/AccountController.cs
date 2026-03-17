using Microsoft.AspNetCore.Mvc;
using SportsSite.Data;
using SportsSite.Models;
using SportsSite.Entity;
using SportsSite.IServices;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Logging;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common;
using Umbraco.Cms.Web.Common.Security;
using Umbraco.Cms.Web.Website.Controllers;
using Microsoft.EntityFrameworkCore;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Identity;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace SportsSite.Controllers
{
    public class AccountController : Controller
    {
        private readonly IMemberService _memberService;
        private readonly IMemberManager _memberManager;
        private readonly IMemberSignInManager _memberSignInManager;
        private readonly ILogger<AccountController> _logger;
        private readonly AppDbContext _db;
        private readonly IUmbracoContextAccessor _umbracoContextAccessor;
        private readonly IUmbracoHelperAccessor _umbracoHelperAccessor;
        private readonly IEmailService _emailService;
        private UmbracoHelper _umbracoHelper;
        public AccountController(
            IMemberService memberService,
            IMemberManager memberManager,
            IMemberSignInManager memberSignInManager,
            ILogger<AccountController> logger,
            AppDbContext db,
            IUmbracoContextAccessor umbracoContextAccessor, 
            IUmbracoHelperAccessor umbracoHelperAccessor,
            IEmailService emailService
            )
        {
            _memberService = memberService;
            _memberManager = memberManager;
            _memberSignInManager = memberSignInManager;
            _logger = logger;
            _db = db;
            _umbracoContextAccessor = umbracoContextAccessor;
            _umbracoHelperAccessor = umbracoHelperAccessor;
            _emailService = emailService;
            // Get the actual helper instance
            if (_umbracoHelperAccessor.TryGetUmbracoHelper(out var helper))
            {
                _umbracoHelper = helper;
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string firstname, string lastname, string email, string password, string confirmPassword,
    string phone, string company, string street1, string street2, string city, string state, string zip, string country, bool newsletter)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Email and password are required.";
                return Redirect("/register");
            }

            if (password != confirmPassword)
            {
                TempData["Error"] = "Passwords do not match.";
                return Redirect("/register");
            }

            var existing = await _memberManager.FindByEmailAsync(email);
            if (existing != null)
            {
                TempData["Error"] = "An account with this email already exists.";
                return Redirect("/register");
            }

            var fullName = $"{firstname} {lastname}";

            // ✅ Create member using Identity
            var member = new MemberIdentityUser
            {
                UserName = email,
                Email = email,
                Name = fullName,
                MemberTypeAlias = "customer",
                IsApproved = true
            };

            var result = await _memberManager.CreateAsync(member, password);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Failed to create account.";
                return Redirect("/register");
            }

            var contentMember = _memberService.GetByUsername(email);

            contentMember.SetValue("firstName", firstname);
            contentMember.SetValue("lastName", lastname);
            contentMember.SetValue("phoneNumber", phone);
            contentMember.SetValue("company", company);
            contentMember.SetValue("street1", street1);
            contentMember.SetValue("street2", street2);
            contentMember.SetValue("city", city);
            contentMember.SetValue("state", state);
            contentMember.SetValue("zip", zip);
            contentMember.SetValue("country", country);
            contentMember.SetValue("newsletter", newsletter);
            contentMember.SetValue("email", email);
            _memberService.Save(contentMember);

            // Send welcome email
            try
            {
                await _emailService.SendWelcomeEmailAsync(email, fullName);
                _logger.LogInformation("Welcome email sent to {Email}", email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send welcome email to {Email}", email);
                // Don't fail registration if email fails
            }

            TempData["Success"] = "Account created successfully. A welcome email has been sent to your inbox.";
            return Redirect("/account/member-dashboard");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            var member = await _memberManager.FindByEmailAsync(email);
            if (member == null)
            {
                TempData["LoginError"] = "No account found with that email.";
                return Redirect("/account/login");
            }

            var result = await _memberSignInManager.PasswordSignInAsync(email, password, true, false);
            if (result.Succeeded)
            {
                var returnUrl = TempData["ReturnUrl"] as string;
                if (!string.IsNullOrWhiteSpace(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return Redirect("/account/member-dashboard");
            }

            TempData["LoginError"] = "Invalid email or password.";
            return Redirect("/login");
        }

        [HttpPost]
        [Route("account/logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _memberSignInManager.SignOutAsync();
            return Redirect("/account/login");
        }

        [HttpGet]
        [Route("account/forgot-password")]
        public IActionResult ForgotPassword()
        {
            // Get root content node to provide model for header/footer
            IPublishedContent model = null;
            if (_umbracoHelper != null)
            {
                model = _umbracoHelper.ContentAtRoot()?.FirstOrDefault();
            }
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("account/forgot-password")]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            // Get root content node to provide model for header/footer
            IPublishedContent model = null;
            if (_umbracoHelper != null)
            {
                model = _umbracoHelper.ContentAtRoot()?.FirstOrDefault();
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["Error"] = "Please enter your email address.";
                return View(model);
            }

            var member = await _memberManager.FindByEmailAsync(email);
            if (member == null)
            {
                // Don't reveal that the user doesn't exist for security reasons
                TempData["Success"] = "If an account exists with that email, a password reset link has been sent.";
                return View(model);
            }

            // Generate password reset token
            var token = await _memberManager.GeneratePasswordResetTokenAsync(member);
            
            // Encode the token for URL
            var encodedToken = Uri.EscapeDataString(token);
            var userId = member.Id;

            // Create reset password URL
            var resetUrl = $"{Request.Scheme}://{Request.Host}/account/reset-password?userId={userId}&token={encodedToken}";

            // Send password reset email
            try
            {
                var emailSent = await _emailService.SendPasswordResetEmailAsync(email, member.Name ?? "User", resetUrl);
                if (emailSent)
                {
                    _logger.LogInformation("Password reset email sent to {Email}", email);
                    TempData["Success"] = "If an account exists with that email, a password reset link has been sent. Please check your email.";
                }
                else
                {
                    _logger.LogWarning("Failed to send password reset email to {Email}", email);
                    TempData["Error"] = "Failed to send password reset email. Please try again later.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process password reset request for {Email}", email);
                TempData["Error"] = "Failed to process password reset request. Please try again later.";
            }

            return View(model);
        }

        [HttpGet]
        [Route("account/reset-password")]
        public async Task<IActionResult> ResetPassword(string userId, string token)
        {
            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] = "Invalid password reset link.";
                return Redirect("/account/forgot-password");
            }

            var member = await _memberManager.FindByIdAsync(userId);
            if (member == null)
            {
                TempData["Error"] = "Invalid password reset link.";
                return Redirect("/account/forgot-password");
            }

            // Decode the token
            var decodedToken = Uri.UnescapeDataString(token);

            // Get root content node to provide model for header/footer
            IPublishedContent model = null;
            if (_umbracoHelper != null)
            {
                model = _umbracoHelper.ContentAtRoot()?.FirstOrDefault();
            }

            ViewBag.UserId = userId;
            ViewBag.Token = decodedToken;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Route("account/reset-password")]
        public async Task<IActionResult> ResetPassword(string userId, string token, string password, string confirmPassword)
        {
            // Get root content node to provide model for header/footer (declare once at the start)
            IPublishedContent model = null;
            if (_umbracoHelper != null)
            {
                model = _umbracoHelper.ContentAtRoot()?.FirstOrDefault();
            }

            if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
            {
                TempData["Error"] = "Invalid password reset link.";
                return Redirect("/account/forgot-password");
            }

            if (string.IsNullOrWhiteSpace(password))
            {
                TempData["Error"] = "Password is required.";
                ViewBag.UserId = userId;
                ViewBag.Token = token;
                return View(model);
            }

            if (password != confirmPassword)
            {
                TempData["Error"] = "Passwords do not match.";
                ViewBag.UserId = userId;
                ViewBag.Token = token;
                return View(model);
            }

            var member = await _memberManager.FindByIdAsync(userId);
            if (member == null)
            {
                TempData["Error"] = "Invalid password reset link.";
                return Redirect("/account/forgot-password");
            }

            // Decode the token
            var decodedToken = Uri.UnescapeDataString(token);

            // Reset the password
            var result = await _memberManager.ResetPasswordAsync(member, decodedToken, password);
            
            if (result.Succeeded)
            {
                // Send password reset confirmation email
                try
                {
                    await _emailService.SendPasswordResetConfirmationEmailAsync(member.Email ?? string.Empty, member.Name ?? "User");
                    _logger.LogInformation("Password reset confirmation email sent to {Email}", member.Email);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send password reset confirmation email to {Email}", member.Email);
                    // Don't fail password reset if email fails
                }

                TempData["Success"] = "Your password has been reset successfully. A confirmation email has been sent. You can now login with your new password.";
                return Redirect("/login");
            }

            // Handle errors
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            TempData["Error"] = $"Failed to reset password: {errors}";
            ViewBag.UserId = userId;
            ViewBag.Token = token;
            return View(model);
        }
        [HttpPost]
        [Route("contact/submit")]
        public IActionResult Submit(string name, string email, string message)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(message))
            {
                TempData["Error"] = "All fields are required.";
                return Redirect("/contact");
            }

            var submission = new ContactSubmission
            {
                Name = name,
                Email = email,
                Message = message
            };

            _db.ContactSubmissions.Add(submission);
            _db.SaveChanges();

            _logger.LogInformation("Contact form saved for {Email}", email);
            TempData["Success"] = "Thanks for contacting us!";
            return Redirect("/contactus");
        }
        [HttpGet]
        [Route("account/myaccount")]
        public async Task<IActionResult> MyAccount()
        {
            // Fetch published content node for MyAccount
            if (_umbracoHelper == null)
            {
                return StatusCode(500, "UmbracoHelper not available.");
            }

            var contentNode = _umbracoHelper.ContentAtRoot().SelectMany(x => x.DescendantsOrSelf()).FirstOrDefault(x => x.ContentType.Alias == "myAccount");


            if (contentNode == null)
                return NotFound("MyAccount page not found in Umbraco.");

            var memberId = await GetCurrentMemberDbIdAsync(); // your existing logic

            var addresses = _db.Addresses
                .Where(a => a.MemberId == memberId)
                .ToList();

            var orders = _db.Orders
                .Where(o => o.MemberId == memberId)
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.CreatedAt)
                .ToList();

            var accountData = new MyAccountDocModel
            {
                Addresses = addresses,
                Orders = orders
            };
            var model = new MyAccountViewModel(contentNode)
            {
                AccountData = accountData
            };

            return View(model);
        }
        private async Task<int> GetCurrentMemberDbIdAsync()
        {
            var member = await _memberManager.GetCurrentMemberAsync();
            return member != null ? Convert.ToInt32(member.Id) : 0;
        }
        [HttpGet]
        [Route("account/blog")]
        public IActionResult Blog()
        {
            if (_umbracoHelper == null)
                return StatusCode(500, "UmbracoHelper not available.");

            // Find the Blog container node
            var blogNode = _umbracoHelper.ContentAtRoot()
                .SelectMany(x => x.DescendantsOrSelf())
                .FirstOrDefault(x => x.ContentType.Alias == "blog");

            if (blogNode == null)
                return NotFound("Blog page not found.");

            var blogPosts = blogNode.Children()
                .Where(x => x.ContentType.Alias == "blogPost")
                .OrderByDescending(x => x.Value<DateTime>("publishDate"))
                .ToList();

            ViewData["Posts"] = blogPosts;
            return View("Blog", blogNode); // Renders Views/Blog.cshtml
        }
        [HttpGet]
        [Route("account/blog/{slug}")]
        public IActionResult BlogPost(string slug)
        {
            if (_umbracoHelper == null)
                return StatusCode(500, "UmbracoHelper not available.");

            var post = _umbracoHelper.ContentAtRoot()
                .SelectMany(x => x.DescendantsOrSelf())
                .FirstOrDefault(x => x.ContentType.Alias == "blogPost" && x.UrlSegment == slug);

            if (post == null)
                return NotFound("Blog post not found.");

            return View("BlogPost", post); // Renders Views/BlogPost.cshtml
        }

    }
}
