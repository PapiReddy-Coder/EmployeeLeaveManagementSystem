using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace EmployeeLeaveManagementSystem.DTOs;

public class ProfilePictureUploadRequest
{
    [Required(ErrorMessage = "A profile picture is required.")]
    public IFormFile File { get; set; } = null!;
}