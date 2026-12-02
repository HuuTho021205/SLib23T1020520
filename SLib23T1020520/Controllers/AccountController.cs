using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1020520.BusinessLayer;

namespace SLib23T1020520.WebApp.Controllers;

[Authorize]
public class AccountController(EmployeeService _employeeService) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        ViewBag.UserName = username;

        // Kiểm tra thông tin đăng nhập đúng hay không ?
        var employee = await _employeeService.AuthenticateAsync(username, password);
        if (employee == null)
        {
            ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không đúng");
            return View();
        }

        // Tạo thông tin của người dùng để ghi trong giấy chứng nhận
        WebUserData userData = new WebUserData()
        {
            UserId = employee.EmployeeId.ToString(),
            UserName = employee.Email,
            DisplayName = employee.FullName,
            Email = employee.Email,
            Roles = employee.SelectedRoles
        };

        // Tạo ra giấy chứng nhận
        var principal = userData.CreatePrincipal();

        // Đăng nhập (cấp giấy chứng nhận)
        await HttpContext.SignInAsync(principal);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        // Quay về trang chủ
        return RedirectToAction("Index", "Home");
    }

    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Login");
    }

    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}