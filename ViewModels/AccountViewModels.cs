using System.ComponentModel.DataAnnotations;

namespace LVCloneExam.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email sai định dạng.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    public bool RememberMe { get; set; } = true;
}

public class RegisterViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên."), StringLength(120, ErrorMessage = "Họ tên tối đa 120 ký tự.")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email sai định dạng.")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."),
     StringLength(30, ErrorMessage = "Số điện thoại tối đa 30 ký tự."),
     RegularExpression(@"^\+?[0-9]{8,15}$", ErrorMessage = "Số điện thoại không hợp lệ (chỉ số, 8-15 ký tự).")]
    public string Phone { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập lại mật khẩu."),
     DataType(DataType.Password),
     Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại không khớp.")]
    public string ConfirmPassword { get; set; } = "";
}
