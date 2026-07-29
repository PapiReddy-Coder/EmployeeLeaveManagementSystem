using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeLeaveManagementSystem.Models;

public class EmployeeProfile
{
    public int EmployeeProfileId { get; set; }
    public int UserId { get; set; }

    [MaxLength(30)] public string? PhoneNumber { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
    [Column(TypeName = "date")] public DateTime? DateOfBirth { get; set; }
    [MaxLength(100)] public string? EmergencyContactName { get; set; }
    [MaxLength(30)] public string? EmergencyContactPhone { get; set; }

    [MaxLength(50)] public string? EmployeeCode { get; set; }
    [MaxLength(100)] public string? Designation { get; set; }
    [Column(TypeName = "date")] public DateTime? DateOfJoining { get; set; }
    [MaxLength(50)] public string? EmploymentType { get; set; }
    [MaxLength(150)] public string? WorkLocation { get; set; }

    [MaxLength(1000)] public string? ProfilePicturePath { get; set; }
    [MaxLength(150)] public string? ProfilePictureContentType { get; set; }
    [MaxLength(260)] public string? ProfilePictureFileName { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedDate { get; set; }
    public User User { get; set; } = null!;
}
