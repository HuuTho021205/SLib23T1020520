using SLib23T1020520.Models.Entities;

namespace SLib23T1020520.Models.DTOS;

/// <summary>
/// DTO biểu diễn thông tin liên kết tác giả - đầu sách kèm tên tác giả.
/// </summary>
public class BookAuthorDTO : BookAuthor
{
    /// <summary>Tên tác giả (lấy từ <c>Authors.AuthorName</c>).</summary>
    public string AuthorName { get; set; } = string.Empty;
}