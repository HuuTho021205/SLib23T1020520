using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1020520.BusinessLayer;
using SLib23T1020520.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace SLib23T1020520.WebApp.Controllers
{
    [Authorize]
    public class AuthorController(AuthorService _authorService) : Controller
    {
        // hiển thị danh sách
        public async Task<IActionResult> Index()
        {
            try
            {
                var model = await _authorService.ListAsync();
                return View(model);
            }
            catch (Exception ex)
            {
                //ghi lại log lỗi
                return Content("Hệ thống hiện đang quá tải. Vui lòng thử lại sau vài phút");
            }
        }
        // giao diện để nhập tác giả cần tạo
        public IActionResult Create()
        {
            ViewBag.title = "Bổ sung tác giả mới";
            var model = new Author();
            {
                model.AuthorId = 0;
            };
            return View("Edit", model);
        }

        // giao diện để nhập tác giả cần sửa
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.title = "Cập nhật thông tin tác giả";
            var model = await _authorService.GetAsync(id);
            if (model == null)
            {
                return RedirectToAction("Index");
            }
            return View(model);
        }

        public async Task<IActionResult> SaveData(Author data)
        {
            try
            {
            //TODO: phải kiểm tra dữ liệu đầu vào
            if (string.IsNullOrWhiteSpace(data.AuthorName))
                ModelState.AddModelError(nameof(data.AuthorName), "Tên tác giả không được để trống");

            if (data.BirthDate.HasValue)
                if (data.BirthDate.Value > DateTime.Today)
                    ModelState.AddModelError(nameof(data.BirthDate), "Phải sinh trước hôm nay");
            // dựa vào giá trị của thuộc tính ModelState.IsValid để kiểm tra tính hợp lệ
            if (!ModelState.IsValid)
            {
                return View("Edit", data);
            }    
            if (data.AuthorId == 0)
            {
                await _authorService.AddAsync(data);
            }
            else
            {
                await _authorService.UpdateAsync(data);
            }
            return RedirectToAction("Index");
            }
            catch (Exception ex) {
                ModelState.AddModelError("Error", ex.Message);
                return View("Edit", data);
            }

        }

        // giao diện để hỏi xác nhận xóa một tác giả
        public async Task<IActionResult> Delete(int id)
        {
            if(Request.Method == "POST")
            {
                await _authorService.DeleteAsync(id);
                return RedirectToAction("Index");
            }
            var model = await _authorService.GetAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }

        /// <summary>
        /// Lấy tác giả theo mã; trả về <c>null</c> nếu mã không hợp lệ hoặc tác giả không tồn tại.
        /// </summary>
        private async Task<Author?> FindAsync(int id)
        {
            try
            {
                return await _authorService.GetAsync(id);
            }
            catch (ValidationException)
            {
                return null;
            }
        }
    }
}