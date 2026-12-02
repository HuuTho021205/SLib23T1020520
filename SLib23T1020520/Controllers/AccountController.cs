using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SLib23T1020520.WebApp.Controllers;
[Authorize]    

    public class AccountController : Controller
    {
    [AllowAnonymous]
    [HttpGet]
        public IActionResult Login()
        {
            return View();
        }
    [AllowAnonymous]
    [HttpPost]
        public async Task<IActionResult> Login (String username, String password)
        {
            //TODO: Kiểm tra thông tin đăng nhập đúng hay không ?
            if(username != "admin")
            {
                ModelState.AddModelError("Error", "Đăng nhập thất bại");
                return View();
            }
            // Tạo thông tin của người dùng để ghi trong giấy chứng nhận
            WebUserData userData = new WebUserData()
            {
                UserId = username,
                UserName = username,
                DisplayName = "Quản trị hệ thống",
                Email = "admin@slib.com",
                Roles = new List<String>() { WebUserRoles.Employee }
            };
            // Tạo ra giấy chứng nhận
            var principal = userData.CreatePrincipal();

            // Đăng nhập (cấp giấy chứng nhận)
            await HttpContext.SignInAsync(principal);

            // Quay về trang chủ
            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Login");
        }
    }

 