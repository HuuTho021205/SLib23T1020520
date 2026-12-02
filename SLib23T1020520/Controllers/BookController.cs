using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SLib23T1020520.BusinessLayer;
using SLib23T1020520.Models.Constants;
using SLib23T1020520.Models.DTOS;
using SLib23T1020520.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace SLib23T1020520.WebApp.Controllers;
[Authorize]
public class BookController(
    BookService _bookService,
    CategoryService _categoryService,
    AuthorService _authorService,
    PublisherService _publisherService,
    LanguageService _languageService,
    LocationService _locationService) : Controller
{
    private const int DefaultPageSize = 10;

    // Hiển thị danh sách, tìm kiếm/lọc và phân trang đầu sách
    public async Task<IActionResult> Index(
        int page = 1,
        string searchValue = "",
        int categoryId = 0,
        int publisherId = 0,
        int languageId = 0,
        string status = "")
    {
        try
        {
            if (page <= 0) page = 1;

            bool? isActive = status switch
            {
                "active" => true,
                "inactive" => false,
                _ => null
            };

            var (items, rowCount) = await _bookService.ListAsync(
                page,
                DefaultPageSize,
                searchValue,
                categoryId,
                publisherId,
                languageId,
                isActive);

            int pageCount = (int)Math.Ceiling((double)rowCount / DefaultPageSize);

            ViewBag.Page = page;
            ViewBag.PageSize = DefaultPageSize;
            ViewBag.RowCount = rowCount;
            ViewBag.PageCount = pageCount;
            ViewBag.SearchValue = searchValue ?? string.Empty;
            ViewBag.CategoryId = categoryId;
            ViewBag.PublisherId = publisherId;
            ViewBag.LanguageId = languageId;
            ViewBag.Status = status ?? string.Empty;

            ViewBag.Categories = await _categoryService.ListAsync();
            ViewBag.Publishers = await _publisherService.ListAsync();
            ViewBag.Languages = await _languageService.ListAsync();

            return View(items);
        }
        catch (Exception)
        {
            return Content("Hệ thống hiện đang quá tải. Vui lòng thử lại sau vài phút.");
        }
    }

    // Giao diện bổ sung đầu sách mới
    public async Task<IActionResult> Create()
    {
        ViewBag.Title = "Bổ sung đầu sách mới";
        var model = new BookDTO
        {
            BookId = 0,
            Authors = new List<BookAuthorDTO>
            {
                new() { AuthorOrder = 1, Contribution = "Tác giả chính" }
            }
        };

        await PopulateDropdownsAsync(isCreate: true);
        return View("Edit", model);
    }

    // Giao diện cập nhật thông tin đầu sách
    public async Task<IActionResult> Edit(int id)
    {
        ViewBag.Title = "Cập nhật thông tin đầu sách";
        var model = await FindAsync(id);
        if (model == null)
            return RedirectToAction(nameof(Index));

        if (model.Authors.Count == 0)
            model.Authors.Add(new BookAuthorDTO { AuthorOrder = 1 });

        await PopulateDropdownsAsync(isCreate: false);
        return View(model);
    }

    // Lưu dữ liệu bổ sung hoặc cập nhật đầu sách
    [HttpPost]
    public async Task<IActionResult> SaveData(BookDTO data)
    {
        try
        {
            data.Authors = (data.Authors ?? new List<BookAuthorDTO>())
                .Where(a => a.AuthorId > 0)
                .ToList();

            data.SelectedCategoryIds = (data.SelectedCategoryIds ?? new List<int>())
                .Where(id => id > 0)
                .Distinct()
                .ToList();

            if (string.IsNullOrWhiteSpace(data.Title))
                ModelState.AddModelError(nameof(data.Title), "Nhan đề sách không được để trống.");

            if (data.SelectedCategoryIds.Count == 0)
                ModelState.AddModelError(nameof(data.SelectedCategoryIds), "Vui lòng chọn ít nhất một thể loại.");

            if (data.Authors.Count == 0)
                ModelState.AddModelError(nameof(data.Authors), "Vui lòng chọn ít nhất một tác giả.");

            if (!ModelState.IsValid)
            {
                await PrepareEditFailureViewAsync(data);
                return View("Edit", data);
            }

            if (data.BookId == 0)
            {
                int newBookId = await _bookService.AddAsync(data);
                TempData["SuccessMessage"] = "Bổ sung đầu sách thành công. Bạn có thể nhập thêm bản sao sách vào kho bên dưới.";
                return RedirectToAction(nameof(Copies), new { id = newBookId });
            }
            else
            {
                bool updated = await _bookService.UpdateAsync(data);
                if (!updated)
                    return RedirectToAction(nameof(Index));

                TempData["SuccessMessage"] = "Cập nhật thông tin đầu sách thành công.";
                return RedirectToAction(nameof(Index));
            }
        }
        catch (ValidationException ex)
        {
            ModelState.AddModelError("Error", ex.Message);
            await PrepareEditFailureViewAsync(data);
            return View("Edit", data);
        }
        catch (Exception ex)
        {
            ModelState.AddModelError("Error", ex.Message);
            await PrepareEditFailureViewAsync(data);
            return View("Edit", data);
        }
    }

    // Khóa / Mở lưu hành đầu sách
    [HttpPost]
    public async Task<IActionResult> ToggleStatus(int id, bool isActive)
    {
        try
        {
            bool result = await _bookService.SetActiveStatusAsync(id, isActive);
            if (result)
            {
                TempData["SuccessMessage"] = isActive
                    ? "Đã mở lưu hành đầu sách thành công."
                    : "Đã ngừng lưu hành đầu sách thành công.";
            }
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi cập nhật trạng thái lưu hành của sách.";
        }

        return RedirectToAction(nameof(Index));
    }

    // Xác nhận và xử lý xóa đầu sách
    public async Task<IActionResult> Delete(int id)
    {
        if (Request.Method == "POST")
        {
            try
            {
                await _bookService.DeleteAsync(id);
                TempData["SuccessMessage"] = "Đã xóa đầu sách thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (ValidationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        var model = await FindAsync(id);
        if (model == null)
            return RedirectToAction(nameof(Index));

        ViewBag.InUsed = await _bookService.InUsedAsync(id);
        return View(model);
    }

    // =====================================================================
    // QUẢN LÝ BẢN SAO SÁCH (BookCopies) CỦA ĐẦU SÁCH
    // =====================================================================

    public async Task<IActionResult> Copies(int id)
    {
        var book = await FindAsync(id);
        if (book == null)
            return RedirectToAction(nameof(Index));

        ViewBag.Book = book;
        ViewBag.Locations = (await _locationService.ListAsync()).Where(l => l.IsActive).ToList();

        var copies = await _bookService.ListCopiesByBookAsync(id);
        return View(copies);
    }

    [HttpPost]
    public async Task<IActionResult> AddCopies(
        int bookId,
        int quantity,
        int? locationId,
        DateTime? acquisitionDate,
        decimal? acquisitionPrice,
        string copyCondition,
        string? notes)
    {
        try
        {
            var template = new BookCopy
            {
                BookId = bookId,
                LocationId = locationId,
                AcquisitionDate = acquisitionDate,
                AcquisitionPrice = acquisitionPrice,
                CopyCondition = copyCondition,
                CopyStatus = DatabaseConstant.BOOKCOPIES_COPYSTATUS_AVAILABLE,
                Notes = notes
            };

            int added = await _bookService.AddCopiesAsync(template, quantity);
            TempData["SuccessMessage"] = $"Đã nhập kho thành công {added} bản sao sách (mã vạch được tự động cấp phát).";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi nhập bản sao sách.";
        }

        return RedirectToAction(nameof(Copies), new { id = bookId });
    }

    [HttpPost]
    public async Task<IActionResult> UpdateCopy(
        int bookCopyId,
        int bookId,
        int? locationId,
        DateTime? acquisitionDate,
        decimal? acquisitionPrice,
        string copyCondition,
        string copyStatus,
        string? notes)
    {
        try
        {
            var copy = new BookCopy
            {
                BookCopyId = bookCopyId,
                BookId = bookId,
                LocationId = locationId,
                AcquisitionDate = acquisitionDate,
                AcquisitionPrice = acquisitionPrice,
                CopyCondition = copyCondition,
                CopyStatus = copyStatus,
                Notes = notes
            };

            bool updated = await _bookService.UpdateCopyAsync(copy);
            if (updated)
                TempData["SuccessMessage"] = "Cập nhật thông tin bản sao thành công.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi cập nhật bản sao sách.";
        }

        return RedirectToAction(nameof(Copies), new { id = bookId });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCopy(int id, int bookId)
    {
        try
        {
            bool deleted = await _bookService.DeleteCopyAsync(id);
            if (deleted)
                TempData["SuccessMessage"] = "Đã xóa bản sao sách khỏi kho.";
        }
        catch (ValidationException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception)
        {
            TempData["ErrorMessage"] = "Có lỗi xảy ra khi xóa bản sao sách.";
        }

        return RedirectToAction(nameof(Copies), new { id = bookId });
    }

    // =====================================================================
    // CÁC HÀM HỖ TRỢ NỘI BỘ
    // =====================================================================

    private async Task<BookDTO?> FindAsync(int id)
    {
        try
        {
            return await _bookService.GetAsync(id);
        }
        catch (ValidationException)
        {
            return null;
        }
    }

    private async Task PopulateDropdownsAsync(bool isCreate)
    {
        var categories = await _categoryService.ListAsync();
        var authors = await _authorService.ListAsync();
        var publishers = await _publisherService.ListAsync();
        var languages = await _languageService.ListAsync();

        ViewBag.Categories = isCreate ? categories.Where(c => c.IsActive).ToList() : categories;
        ViewBag.Authors = isCreate ? authors.Where(a => a.IsActive).ToList() : authors;
        ViewBag.Publishers = isCreate ? publishers.Where(p => p.IsActive).ToList() : publishers;
        ViewBag.Languages = isCreate ? languages.Where(l => l.IsActive).ToList() : languages;
    }

    private async Task PrepareEditFailureViewAsync(BookDTO data)
    {
        ViewBag.Title = data.BookId == 0 ? "Bổ sung đầu sách mới" : "Cập nhật thông tin đầu sách";
        if (data.Authors.Count == 0)
            data.Authors.Add(new BookAuthorDTO { AuthorOrder = 1 });

        await PopulateDropdownsAsync(isCreate: data.BookId == 0);
    }
}